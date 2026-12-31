import { Router } from 'express';
import { db, now, jparse, getSetting, setSetting } from '../db.js';
import { optionalAuth, requireAuth, publicUser } from '../auth.js';
import { hydratePost, visiblePostIds, recordActivity } from '../helpers.js';

const router = Router();

const TOPICS = [
  { id: 'travel', name: 'Travel', emoji: '✈️', color: '#0EA5E9' },
  { id: 'food', name: 'Food', emoji: '🍜', color: '#F97316' },
  { id: 'fashion', name: 'Fashion', emoji: '👗', color: '#EC4899' },
  { id: 'photography', name: 'Photography', emoji: '📷', color: '#8B5CF6' },
  { id: 'fitness', name: 'Fitness', emoji: '🏋️', color: '#22C55E' },
  { id: 'music', name: 'Music', emoji: '🎵', color: '#EAB308' },
  { id: 'art', name: 'Art & Design', emoji: '🎨', color: '#F43F5E' },
  { id: 'tech', name: 'Tech', emoji: '💻', color: '#6366F1' },
  { id: 'nature', name: 'Nature', emoji: '🌿', color: '#10B981' },
  { id: 'mood', name: 'Moods', emoji: '✨', color: '#A855F7' },
];

router.get('/', optionalAuth, (_req, res) => {
  const { blocked } = visiblePostIds(null);
  const rows = db.prepare(`SELECT * FROM posts WHERE is_draft=0 AND archived=0 AND scheduled_at IS NULL${blocked.size ? ` AND user_id NOT IN (${[...blocked].map(() => '?').join(',')})` : ''} ORDER BY (SELECT COUNT(*) FROM post_likes l WHERE l.post_id=posts.id) DESC, created_at DESC LIMIT 40`).all(...blocked);
  res.json({
    posts: rows.map(r => hydratePost(r, null)),
    topics: TOPICS,
    hashtags: db.prepare('SELECT * FROM hashtags ORDER BY trending_score DESC LIMIT 12').all(),
    suggested: db.prepare('SELECT * FROM users ORDER BY created_at DESC LIMIT 10').all().map(u => publicUser(u, null)),
  });
});

router.get('/search', optionalAuth, (req, res) => {
  const q = String(req.query.q || '').trim();
  if (!q) return res.json({ users: [], posts: [], hashtags: [], sounds: [] });
  const like = `%${q.replace(/^#|^@/, '')}%`;
  const users = db.prepare('SELECT * FROM users WHERE username LIKE ? OR name LIKE ? OR bio LIKE ? LIMIT 25').all(like, like, like).map(u => publicUser(u, req.userId));
  const posts = db.prepare('SELECT * FROM posts WHERE caption LIKE ? OR location LIKE ? OR mood LIKE ? AND is_draft=0 LIMIT 25').all(like, like, like).map(p => hydratePost(p, req.userId));
  const hashtags = db.prepare('SELECT * FROM hashtags WHERE tag LIKE ? ORDER BY post_count DESC LIMIT 20').all(`%${q.replace(/^#/, '').toLowerCase()}%`);
  const sounds = db.prepare("SELECT DISTINCT sound FROM posts WHERE type='reel' AND sound LIKE ? LIMIT 20").all(like);
  if (req.userId && q.length > 1) {
    const key = 'recent_searches';
    const list = getSetting(req.userId, key, []);
    const next = [q, ...list.filter(x => x.toLowerCase() !== q.toLowerCase())].slice(0, 15);
    setSetting(req.userId, key, next);
    recordActivity(req.userId, 'search', q);
  }
  return res.json({ users, posts, hashtags, sounds });
});
router.get('/recent-searches', requireAuth, (req, res) => {
  res.json({ queries: getSetting(req.userId, 'recent_searches', []) });
});
router.delete('/recent-searches', requireAuth, (req, res) => {
  setSetting(req.userId, 'recent_searches', []);
  res.json({ queries: [] });
});
router.get('/suggested', requireAuth, (req, res) => {
  const following = new Set(db.prepare('SELECT followee_id FROM follows WHERE follower_id=?').all(req.userId).map(r => r.followee_id));
  const rows = db.prepare('SELECT * FROM users WHERE id!=? AND is_active=1 ORDER BY (SELECT COUNT(*) FROM follows f WHERE f.followee_id=users.id) DESC LIMIT 30').all(req.userId)
    .filter(u => !following.has(u.id));
  res.json({ users: rows.slice(0, 15).map(u => publicUser(u, req.userId)) });
});
router.get('/trending', (_req, res) => {
  res.json({
    hashtags: db.prepare('SELECT * FROM hashtags ORDER BY trending_score DESC LIMIT 20').all(),
    moods: db.prepare("SELECT mood, COUNT(*) c FROM posts WHERE mood!='' AND is_draft=0 GROUP BY mood ORDER BY c DESC LIMIT 10").all(),
    locations: db.prepare("SELECT location, COUNT(*) c FROM posts WHERE location!='' AND is_draft=0 GROUP BY location ORDER BY c DESC LIMIT 10").all(),
    topics: TOPICS,
  });
});
router.get('/topic/:id', optionalAuth, (req, res) => {
  const q = `%${req.params.id}%`;
  const rows = db.prepare(`SELECT * FROM posts WHERE (hashtags LIKE ? OR caption LIKE ? OR mood LIKE ?) AND is_draft=0 AND archived=0 ORDER BY created_at DESC LIMIT 30`).all(q, q, q);
  res.json({ posts: rows.map(r => hydratePost(r, req.userId)) });
});

export default router;
