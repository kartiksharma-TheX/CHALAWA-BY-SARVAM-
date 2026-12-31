import { Router } from 'express';
import { db, now, jparse } from '../db.js';
import { requireAuth } from '../auth.js';
import { hydratePost } from '../helpers.js';

const router = Router();

router.get('/overview', requireAuth, (req, res) => {
  const userId = req.userId;
  const posts = db.prepare('SELECT * FROM posts WHERE user_id=? AND is_draft=0 AND archived=0 AND scheduled_at IS NULL').all(userId);
  const likes = db.prepare('SELECT COUNT(*) c FROM post_likes l JOIN posts p ON p.id=l.post_id WHERE p.user_id=?').get(userId).c;
  const comments = db.prepare('SELECT COUNT(*) c FROM comments c JOIN posts p ON p.id=c.post_id WHERE p.user_id=?').get(userId).c;
  const shares = db.prepare('SELECT COALESCE(SUM(share_count),0) c FROM posts WHERE user_id=?').get(userId).c;
  const followers = db.prepare('SELECT COUNT(*) c FROM follows WHERE followee_id=?').get(userId).c;
  const profileVisits = db.prepare("SELECT COUNT(*) c FROM activity WHERE target=? AND action='profile_view'").get(userId).c;
  const saves = db.prepare('SELECT COUNT(*) c FROM saves s JOIN posts p ON p.id=s.post_id WHERE p.user_id=?').get(userId).c;
  const views = likes * 12 + comments * 4 + shares * 8 + followers * 3;
  const engagement = posts.length ? Number((((likes + comments + saves + shares) / posts.length) / Math.max(1, followers) * 100).toFixed(2)) : 0;
  res.json({
    accounts_reached: views, impressions: views * 2, likes, comments, shares, saves,
    profile_visits: profileVisits, followers, posts: posts.length, engagement_rate: engagement,
    top_posts: posts.map(p => hydratePost(p, userId)).sort((a, b) => b.like_count - a.like_count).slice(0, 5),
  });
});
router.get('/audience', requireAuth, (req, res) => {
  const followers = db.prepare('SELECT u.* FROM follows f JOIN users u ON u.id=f.follower_id WHERE f.followee_id=?').all(req.userId);
  const byCountry = {}; const byHour = {}; const byGender = {};
  for (const f of followers) {
    const loc = (f.location || 'Unknown').split(',').pop().trim() || 'Unknown';
    byCountry[loc] = (byCountry[loc] || 0) + 1;
    const hr = f.created_at ? new Date(f.created_at).getHours() : 0;
    byHour[hr] = (byHour[hr] || 0) + 1;
    const g = f.pronouns?.toLowerCase() || 'unspecified';
    byGender[g] = (byGender[g] || 0) + 1;
  }
  const month = new Date().toISOString().slice(0, 7);
  const growth = db.prepare('SELECT COUNT(*) c FROM follows WHERE followee_id=? AND created_at LIKE ?').get(req.userId, month + '%').c;
  res.json({ total: followers.length, growth_this_month: growth, by_location: byCountry, by_hour: byHour, by_pronouns: byGender, top_followers: followers.slice(0, 8).map(u => ({ id: u.id, username: u.username, name: u.name })) });
});
router.get('/content', requireAuth, (req, res) => {
  const rows = db.prepare('SELECT * FROM posts WHERE user_id=? AND is_draft=0 ORDER BY created_at DESC LIMIT 50').all(req.userId);
  res.json({ posts: rows.map(p => ({ id: p.id, type: p.type, caption: p.caption.slice(0, 80), likes: db.prepare('SELECT COUNT(*) c FROM post_likes WHERE post_id=?').get(p.id).c, comments: db.prepare('SELECT COUNT(*) c FROM comments WHERE post_id=?').get(p.id).c, shares: p.share_count, created_at: p.created_at })) });
});
router.get('/drafts', requireAuth, (req, res) => {
  res.json({ drafts: db.prepare('SELECT * FROM posts WHERE user_id=? AND is_draft=1 ORDER BY created_at DESC').all(req.userId).map(p => hydratePost(p, req.userId)) });
});
router.post('/schedule', requireAuth, (req, res) => {
  const id = req.body?.post_id;
  const at = req.body?.scheduled_at;
  if (!id || !at) return res.status(400).json({ error: 'post_id and scheduled_at required' });
  db.prepare('UPDATE posts SET scheduled_at=?,is_draft=0 WHERE id=? AND user_id=?').run(at, id, req.userId);
  res.json({ scheduled: true, scheduled_at: at });
});

export default router;
