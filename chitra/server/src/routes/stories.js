import { Router } from 'express';
import { db, uid, now, jparse, jstring, notify, isFollowing as checkFollow } from '../db.js';
import { optionalAuth, requireAuth, publicUser } from '../auth.js';
import { upload, filesToUrls, saveBase64DataUrl } from '../media.js';

const router = Router();
const DAY = 24 * 60 * 60 * 1000;

function isCloseFriend(ownerId, viewerId) {
  return !!db.prepare('SELECT 1 FROM follows WHERE follower_id=? AND followee_id=? AND close_friend=1').get(ownerId, viewerId);
}
function canSeeStory(story, viewerId) {
  if (story.user_id === viewerId) return true;
  if (!story.close_friends_only) return !!checkFollow(viewerId, story.user_id);
  return isCloseFriend(story.user_id, viewerId);
}

router.post('/', requireAuth, upload.single('media'), (req, res) => {
  const b = req.body || {};
  let media = filesToUrls(req.files || [])[0] || '';
  if (!media && typeof b.media === 'string' && b.media.startsWith('data:')) media = saveBase64DataUrl(b.media, 'story') || '';
  let stickers = [];
  if (typeof b.stickers === 'string') { try { stickers = JSON.parse(b.stickers); } catch {} }
  else if (Array.isArray(b.stickers)) stickers = b.stickers;
  const id = uid('sty_');
  const created = now();
  const expires = new Date(Date.now() + DAY).toISOString();
  db.prepare('INSERT INTO stories (id,user_id,media,media_type,caption,background,stickers,close_friends_only,created_at,expires_at) VALUES (?,?,?,?,?,?,?,?,?,?)')
    .run(id, req.userId, media, b.media_type || (media.match(/\.(mp4|mov|webm)$/i) ? 'video' : 'image'),
      String(b.caption || '').slice(0, 300), String(b.background || '#7C3AED').slice(0, 20),
      jstring(stickers), b.close_friends_only ? 1 : 0, created, expires);
  res.status(201).json({ story: db.prepare('SELECT * FROM stories WHERE id=?').get(id) });
});

router.get('/feed', optionalAuth, (req, res) => {
  if (!req.userId) return res.json({ groups: [] });
  const following = db.prepare('SELECT followee_id FROM follows WHERE follower_id=?').all(req.userId).map(r => r.followee_id);
  const ids = [...new Set([req.userId, ...following])];
  if (!ids.length) return res.json({ groups: [] });
  const rows = db.prepare(`SELECT s.* FROM stories s WHERE s.user_id IN (${ids.map(() => '?').join(',')}) AND s.archived=0 AND s.expires_at>? ORDER BY s.created_at ASC`)
    .all(...ids, now());
  const byUser = new Map();
  for (const s of rows) {
    if (!canSeeStory(s, req.userId)) continue;
    if (!byUser.has(s.user_id)) byUser.set(s.user_id, { stories: [], seen: false });
    const entry = byUser.get(s.user_id);
    const viewed = !!db.prepare('SELECT 1 FROM story_views WHERE story_id=? AND user_id=?').get(s.id, req.userId);
    entry.stories.push({ ...s, stickers: jparse(s.stickers, []), viewed });
    if (!viewed) entry.seen = true;
  }
  const groups = [...byUser.entries()].map(([userId, val]) => ({
    user: publicUser(db.prepare('SELECT * FROM users WHERE id=?').get(userId), req.userId),
    ...val,
  })).sort((a, b) => (b.seen - a.seen) || (a.user.id === req.userId ? -1 : 1));
  res.json({ groups });
});

router.get('/me', requireAuth, (req, res) => {
  const rows = db.prepare('SELECT * FROM stories WHERE user_id=? AND archived=0 AND expires_at>? ORDER BY created_at DESC').all(req.userId, now());
  res.json({ stories: rows.map(s => ({ ...s, stickers: jparse(s.stickers, []), views: db.prepare('SELECT user_id,reply_text,created_at FROM story_views WHERE story_id=?').all(s.id) })) });
});
router.get('/archive', requireAuth, (req, res) => {
  res.json({ stories: db.prepare('SELECT * FROM stories WHERE user_id=? AND archived=1 ORDER BY created_at DESC LIMIT 100').all(req.userId) });
});
router.post('/:id/view', optionalAuth, (req, res) => {
  const s = db.prepare('SELECT * FROM stories WHERE id=?').get(req.params.id);
  if (!s) return res.status(404).json({ error: 'Story not found' });
  if (!canSeeStory(s, req.userId)) return res.status(403).json({ error: 'Cannot view this story' });
  if (req.userId && req.userId !== s.user_id) {
    const existing = db.prepare('SELECT 1 FROM story_views WHERE story_id=? AND user_id=?').get(s.id, req.userId);
    if (!existing) {
      db.prepare('INSERT INTO story_views (story_id,user_id,reply_text,created_at) VALUES (?,?,?,?)').run(s.id, req.userId, req.body?.reply_text || null, now());
      db.prepare('UPDATE stories SET views_count=views_count+1 WHERE id=?').run(s.id);
      if (req.body?.reply_text) notify(s.user_id, req.userId, 'story_reply', s.id, `replied to your story: ${String(req.body.reply_text).slice(0, 60)}`);
      else notify(s.user_id, req.userId, 'story_view', s.id, 'viewed your story');
    }
  }
  const viewers = db.prepare('SELECT u.*, sv.reply_text FROM story_views sv JOIN users u ON u.id=sv.user_id WHERE sv.story_id=? ORDER BY sv.created_at DESC').all(s.id);
  res.json({ views_count: s.views_count + (req.userId && req.userId !== s.user_id ? 1 : 0), viewers: viewers });
});
router.post('/:id/sticker/:index/vote', requireAuth, (req, res) => {
  const s = db.prepare('SELECT * FROM stories WHERE id=?').get(req.params.id);
  if (!s) return res.status(404).json({ error: 'Story not found' });
  const stickers = jparse(s.stickers, []);
  const sticker = stickers[Number(req.params.index)];
  if (!sticker || !['poll', 'quiz', 'slider', 'emoji'].includes(sticker.type)) return res.status(400).json({ error: 'Votable sticker not found' });
  const key = `vote_story_${s.id}_${req.params.index}`;
  if (db.prepare('SELECT 1 FROM settings WHERE user_id=? AND key=?').get(req.userId, key)) return res.status(409).json({ error: 'Already voted' });
  db.prepare('INSERT INTO settings VALUES (?,?,?)').run(req.userId, key, '1');
  if (sticker.type === 'poll' || sticker.type === 'quiz') {
    const idx = Number(req.body?.option);
    sticker.options = sticker.options || [];
    if (sticker.options[idx]) sticker.options[idx].votes = (sticker.options[idx].votes || 0) + 1;
    sticker.voted_option = idx;
  } else {
    sticker.value = req.body?.value;
    sticker.votes = (sticker.votes || 0) + 1;
  }
  db.prepare('UPDATE stories SET stickers=? WHERE id=?').run(jstring(stickers), s.id);
  res.json({ sticker });
});
router.patch('/:id', requireAuth, (req, res) => {
  const s = db.prepare('SELECT * FROM stories WHERE id=? AND user_id=?').get(req.params.id, req.userId);
  if (!s) return res.status(404).json({ error: 'Story not found' });
  db.prepare('UPDATE stories SET caption=?,archived=? WHERE id=?')
    .run(req.body?.caption ?? s.caption, req.body?.archived === undefined ? s.archived : (req.body.archived ? 1 : 0), s.id);
  res.json({ ok: true });
});
router.delete('/:id', requireAuth, (req, res) => {
  db.prepare('DELETE FROM stories WHERE id=? AND user_id=?').run(req.params.id, req.userId);
  res.json({ deleted: true });
});

// Highlights
router.get('/highlights/:userId', optionalAuth, (req, res) => {
  const rows = db.prepare('SELECT * FROM highlights WHERE user_id=? ORDER BY created_at DESC').all(req.params.userId)
    .map(h => ({ ...h, story_ids: jparse(h.story_ids, []) }));
  res.json({ highlights: rows });
});
router.post('/highlights', requireAuth, (req, res) => {
  const title = String(req.body?.title || '').slice(0, 40);
  if (!title) return res.status(400).json({ error: 'Title required' });
  const storyIds = Array.isArray(req.body?.story_ids) ? req.body.story_ids : [];
  const cover = req.body?.cover || (storyIds[0] ? db.prepare('SELECT media FROM stories WHERE id=? AND user_id=?').get(storyIds[0], req.userId)?.media || '' : '');
  const id = uid('hl_');
  db.prepare('INSERT INTO highlights VALUES (?,?,?,?,?,?)').run(id, req.userId, title, cover, jstring(storyIds), now());
  res.status(201).json({ highlight: { id, title, cover, story_ids: storyIds } });
});
router.patch('/highlights/:id', requireAuth, (req, res) => {
  const h = db.prepare('SELECT * FROM highlights WHERE id=? AND user_id=?').get(req.params.id, req.userId);
  if (!h) return res.status(404).json({ error: 'Highlight not found' });
  db.prepare('UPDATE highlights SET title=?,cover=?,story_ids=? WHERE id=?')
    .run(req.body?.title ?? h.title, req.body?.cover ?? h.cover, req.body?.story_ids ? jstring(req.body.story_ids) : h.story_ids, h.id);
  res.json({ ok: true });
});
router.delete('/highlights/:id', requireAuth, (req, res) => {
  db.prepare('DELETE FROM highlights WHERE id=? AND user_id=?').run(req.params.id, req.userId);
  res.json({ deleted: true });
});

export default router;
