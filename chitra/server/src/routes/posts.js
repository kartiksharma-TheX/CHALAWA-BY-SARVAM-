import { Router } from 'express';
import { db, uid, now, jparse, jstring, notify, syncHashtags, extractHashtags, getSetting, setSetting } from '../db.js';
import { optionalAuth, requireAuth, publicUser } from '../auth.js';
import { hydratePost, visiblePostIds, paginate, recordActivity, notBlocked } from '../helpers.js';
import { upload, filesToUrls, saveBase64DataUrl } from '../media.js';

const router = Router();

function mediaFromRequest(req) {
  const urls = filesToUrls(req.files || []);
  if (urls.length) return urls;
  if (Array.isArray(req.body?.media)) {
    return req.body.media.map(m => (typeof m === 'string' && m.startsWith('data:') ? saveBase64DataUrl(m, 'post') : m)).filter(Boolean);
  }
  if (typeof req.body?.media === 'string' && req.body.media.startsWith('data:')) {
    return [saveBase64DataUrl(req.body.media, 'post')].filter(Boolean);
  }
  return [];
}

// Create post (image, carousel, video, text, poll, reel, collab, draft, scheduled)
router.post('/', requireAuth, upload.array('media', 10), (req, res) => {
  const b = req.body || {};
  const media = mediaFromRequest(req);
  const caption = String(b.caption || '').slice(0, 3000);
  const type = ['image', 'carousel', 'video', 'text', 'poll', 'reel'].includes(b.type)
    ? b.type : (media.length > 1 ? 'carousel' : media.length === 1 ? 'image' : 'text');
  if (['image', 'carousel', 'video', 'reel'].includes(type) && !media.length && !b.allow_empty) {
    return res.status(400).json({ error: 'Media is required for this post type' });
  }
  if (type === 'poll' && (!b.poll?.options || b.poll.options.length < 2)) {
    return res.status(400).json({ error: 'Poll needs at least 2 options' });
  }
  const tags = [...new Set([...extractHashtags(caption), ...(Array.isArray(b.hashtags) ? b.hashtags : [])])].slice(0, 30);
  const tagged = Array.isArray(b.tagged_users) ? b.tagged_users.filter(id => db.prepare('SELECT 1 FROM users WHERE id=?').get(id)) : [];
  const collab = Array.isArray(b.collab_with) ? b.collab_with.filter(id => db.prepare('SELECT 1 FROM users WHERE id=?').get(id)) : [];
  const id = uid('pst_');
  db.prepare(`INSERT INTO posts (id,user_id,type,caption,media,location,alt_text,mood,filter,sound,hashtags,tagged_users,collab_with,poll,reel_meta,
              who_can_comment,comments_disabled,hide_likes,branded_content,allow_remix,is_draft,scheduled_at,created_at)
              VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?)`)
    .run(id, req.userId, type, caption, jstring(media), String(b.location || '').slice(0, 120),
      String(b.alt_text || '').slice(0, 500), String(b.mood || '').slice(0, 30), String(b.filter || '').slice(0, 30),
      String(b.sound || '').slice(0, 120), jstring(tags), jstring(tagged), jstring(collab),
      type === 'poll' ? jstring({ question: b.poll.question || caption, options: b.poll.options.map(o => ({ text: String(o), votes: 0 })), voters: [], closes_at: b.poll.closes_at || null }) : null,
      type === 'reel' || b.reel_meta ? jstring({ ...(b.reel_meta || {}), duration: b.reel_meta?.duration || 15, speed: b.reel_meta?.speed || 1 }) : null,
      ['everyone', 'followers', 'none'].includes(b.who_can_comment) ? b.who_can_comment : 'everyone',
      b.comments_disabled ? 1 : 0, b.hide_likes ? 1 : 0, b.branded_content ? 1 : 0, b.allow_remix === false ? 0 : 1,
      b.is_draft ? 1 : 0, b.scheduled_at || null, now());
  syncHashtags(tags);
  for (const tid of tagged) notify(tid, req.userId, 'tag', id, 'tagged you in a post');
  recordActivity(req.userId, type === 'reel' ? 'reel_create' : 'post_create', id);
  const row = db.prepare('SELECT * FROM posts WHERE id=?').get(id);
  res.status(201).json({ post: hydratePost(row, req.userId, { includeComments: true }) });
});

// Feed modes: for_you, following, recent, liked, saved, bookmarks, drafts, scheduled, archive, tagged, map, mood
router.get('/', optionalAuth, (req, res) => {
  const { limit, offset } = paginate(req);
  const mode = String(req.query.mode || 'for_you');
  const { blocked, followed } = visiblePostIds(req.userId);
  let rows = [];
  const blockedSql = blocked.size ? ` AND user_id NOT IN (${[...blocked].map(() => '?').join(',')})` : '';
  const blockedParams = [...blocked];

  if (mode === 'following') {
    if (!req.userId) return res.json({ posts: [] });
    const ids = [...followed, req.userId];
    rows = db.prepare(`SELECT * FROM posts WHERE is_draft=0 AND archived=0 AND scheduled_at IS NULL AND user_id IN (${ids.map(() => '?').join(',')}) ORDER BY created_at DESC LIMIT ? OFFSET ?`)
      .all(...ids, limit, offset);
  } else if (mode === 'liked') {
    if (!req.userId) return res.json({ posts: [] });
    rows = db.prepare('SELECT p.* FROM post_likes l JOIN posts p ON p.id=l.post_id WHERE l.user_id=? AND p.archived=0 ORDER BY l.created_at DESC LIMIT ? OFFSET ?').all(req.userId, limit, offset);
  } else if (mode === 'saved' || mode === 'bookmarks') {
    if (!req.userId) return res.json({ posts: [] });
    const col = req.query.collection_id;
    rows = col
      ? db.prepare('SELECT p.* FROM saves s JOIN posts p ON p.id=s.post_id WHERE s.user_id=? AND s.collection_id=? ORDER BY s.created_at DESC LIMIT ? OFFSET ?').all(req.userId, col, limit, offset)
      : db.prepare('SELECT p.* FROM saves s JOIN posts p ON p.id=s.post_id WHERE s.user_id=? ORDER BY s.created_at DESC LIMIT ? OFFSET ?').all(req.userId, limit, offset);
  } else if (mode === 'drafts') {
    if (!req.userId) return res.json({ posts: [] });
    rows = db.prepare('SELECT * FROM posts WHERE user_id=? AND is_draft=1 ORDER BY created_at DESC LIMIT ? OFFSET ?').all(req.userId, limit, offset);
  } else if (mode === 'scheduled') {
    if (!req.userId) return res.json({ posts: [] });
    rows = db.prepare('SELECT * FROM posts WHERE user_id=? AND scheduled_at IS NOT NULL AND is_draft=0 ORDER BY scheduled_at ASC LIMIT ? OFFSET ?').all(req.userId, limit, offset);
  } else if (mode === 'archive') {
    if (!req.userId) return res.json({ posts: [] });
    rows = db.prepare('SELECT * FROM posts WHERE user_id=? AND archived=1 ORDER BY created_at DESC LIMIT ? OFFSET ?').all(req.userId, limit, offset);
  } else if (mode === 'reels') {
    rows = db.prepare(`SELECT * FROM posts WHERE type='reel' AND is_draft=0 AND archived=0 AND scheduled_at IS NULL${blockedSql} ORDER BY created_at DESC LIMIT ? OFFSET ?`).all(...blockedParams, limit, offset);
  } else if (mode === 'mood') {
    rows = db.prepare(`SELECT * FROM posts WHERE mood=? AND is_draft=0 AND archived=0${blockedSql} ORDER BY created_at DESC LIMIT ? OFFSET ?`).all(req.query.mood || '', ...blockedParams, limit, offset);
  } else if (mode === 'location') {
    rows = db.prepare(`SELECT * FROM posts WHERE location LIKE ? AND is_draft=0 AND archived=0${blockedSql} ORDER BY created_at DESC LIMIT ? OFFSET ?`).all(`%${req.query.location || ''}%`, ...blockedParams, limit, offset);
  } else if (mode === 'hashtag') {
    rows = db.prepare(`SELECT * FROM posts WHERE hashtags LIKE ? AND is_draft=0 AND archived=0${blockedSql} ORDER BY created_at DESC LIMIT ? OFFSET ?`).all(`%"${String(req.query.tag || '').toLowerCase()}"%`, ...blockedParams, limit, offset);
  } else if (mode === 'user') {
    const uidVal = req.query.user_id || req.query.username;
    const user = db.prepare('SELECT * FROM users WHERE id=? OR username=?').get(uidVal, String(uidVal || '').toLowerCase());
    if (!user) return res.status(404).json({ error: 'User not found' });
    if (user.private && !isFollowing(req.userId, user.id) && req.userId !== user.id) return res.json({ posts: [], private: true });
    rows = db.prepare('SELECT * FROM posts WHERE user_id=? AND is_draft=0 AND archived=0 AND scheduled_at IS NULL ORDER BY pinned DESC, created_at DESC LIMIT ? OFFSET ?').all(user.id, limit, offset);
  } else {
    // for_you / recent: rank by engagement with recency
    rows = db.prepare(`SELECT p.*, (SELECT COUNT(*) FROM post_likes l WHERE l.post_id=p.id)*2 + (SELECT COUNT(*) FROM comments c WHERE c.post_id=p.id)*3 AS score
      FROM posts p WHERE p.is_draft=0 AND p.archived=0 AND p.scheduled_at IS NULL${blockedSql}
      ORDER BY ${mode === 'recent' ? 'p.created_at DESC' : "(score + 1.0 / (1.0 + (strftime('%s','now') - strftime('%s',p.created_at))/86400.0)) DESC, p.created_at DESC"}
      LIMIT ? OFFSET ?`).all(...blockedParams, limit, offset);
  }
  res.json({ posts: rows.filter(r => notBlocked(req.userId, r.user_id)).map(r => hydratePost(r, req.userId)) });
});

router.get('/:id', optionalAuth, (req, res) => {
  const row = db.prepare('SELECT * FROM posts WHERE id=?').get(req.params.id);
  if (!row) return res.status(404).json({ error: 'Post not found' });
  if (!notBlocked(req.userId, row.user_id)) return res.status(403).json({ error: 'Unavailable' });
  res.json({ post: hydratePost(row, req.userId, { includeComments: true }) });
});

router.patch('/:id', requireAuth, (req, res) => {
  const row = db.prepare('SELECT * FROM posts WHERE id=? AND user_id=?').get(req.params.id, req.userId);
  if (!row) return res.status(404).json({ error: 'Post not found' });
  const b = req.body || {};
  const fields = []; const values = [];
  for (const key of ['caption', 'location', 'alt_text', 'mood', 'filter', 'who_can_comment', 'scheduled_at']) {
    if (b[key] !== undefined) { fields.push(`${key}=?`); values.push(b[key]); }
  }
  for (const key of ['comments_disabled', 'hide_likes', 'branded_content', 'allow_remix', 'archived', 'pinned', 'is_draft']) {
    if (b[key] !== undefined) { fields.push(`${key}=?`); values.push(b[key] ? 1 : 0); }
  }
  if (b.caption !== undefined) {
    const tags = extractHashtags(b.caption);
    fields.push('hashtags=?'); values.push(jstring(tags));
    syncHashtags(tags);
  }
  if (fields.length) { values.push(req.params.id); db.prepare(`UPDATE posts SET ${fields.join(',')} WHERE id=?`).run(...values); }
  res.json({ post: hydratePost(db.prepare('SELECT * FROM posts WHERE id=?').get(req.params.id), req.userId) });
});
router.delete('/:id', requireAuth, (req, res) => {
  const row = db.prepare('SELECT * FROM posts WHERE id=? AND user_id=?').get(req.params.id, req.userId);
  if (!row) return res.status(404).json({ error: 'Post not found' });
  db.prepare('DELETE FROM posts WHERE id=?').run(req.params.id);
  res.json({ deleted: true });
});

router.post('/:id/like', requireAuth, (req, res) => {
  const row = db.prepare('SELECT * FROM posts WHERE id=?').get(req.params.id);
  if (!row) return res.status(404).json({ error: 'Post not found' });
  if (row.is_draft) return res.status(400).json({ error: 'Cannot like a draft' });
  const liked = !!db.prepare('SELECT 1 FROM post_likes WHERE post_id=? AND user_id=?').get(row.id, req.userId);
  if (liked) db.prepare('DELETE FROM post_likes WHERE post_id=? AND user_id=?').run(row.id, req.userId);
  else {
    db.prepare('INSERT INTO post_likes VALUES (?,?,?)').run(row.id, req.userId, now());
    notify(row.user_id, req.userId, 'like', row.id, 'liked your post');
  }
  res.json({ liked: !liked, like_count: db.prepare('SELECT COUNT(*) c FROM post_likes WHERE post_id=?').get(row.id).c });
});
router.get('/:id/likes', optionalAuth, (req, res) => {
  const rows = db.prepare('SELECT u.* FROM post_likes l JOIN users u ON u.id=l.user_id WHERE l.post_id=? ORDER BY l.created_at DESC LIMIT 100').all(req.params.id);
  res.json({ users: rows.map(u => publicUser(u, req.userId)) });
});

router.post('/:id/save', requireAuth, (req, res) => {
  const row = db.prepare('SELECT * FROM posts WHERE id=?').get(req.params.id);
  if (!row) return res.status(404).json({ error: 'Post not found' });
  const saved = !!db.prepare('SELECT 1 FROM saves WHERE user_id=? AND post_id=?').get(req.userId, row.id);
  const collection = req.body?.collection_id || null;
  if (saved && !collection) db.prepare('DELETE FROM saves WHERE user_id=? AND post_id=?').run(req.userId, row.id);
  else db.prepare('INSERT INTO saves (user_id,post_id,collection_id,created_at) VALUES (?,?,?,?) ON CONFLICT(user_id,post_id) DO UPDATE SET collection_id=excluded.collection_id')
    .run(req.userId, row.id, collection, now());
  res.json({ saved: !saved || !!collection, collection_id: collection });
});
router.post('/:id/share', requireAuth, (req, res) => {
  db.prepare('UPDATE posts SET share_count=share_count+1 WHERE id=?').run(req.params.id);
  const row = db.prepare('SELECT * FROM posts WHERE id=?').get(req.params.id);
  if (row && row.user_id !== req.userId) notify(row.user_id, req.userId, 'share', row.id, 'shared your post');
  res.json({ share_count: row?.share_count || 0, share_url: `chitra://post/${req.params.id}` });
});
router.post('/:id/poll/vote', requireAuth, (req, res) => {
  const row = db.prepare('SELECT * FROM posts WHERE id=? AND type=?').get(req.params.id, 'poll');
  if (!row) return res.status(404).json({ error: 'Poll not found' });
  const poll = jparse(row.poll);
  const idx = Number(req.body?.option);
  if (!Number.isInteger(idx) || idx < 0 || idx >= poll.options.length) return res.status(400).json({ error: 'Invalid option' });
  if (poll.voters.includes(req.userId)) return res.status(409).json({ error: 'Already voted' });
  poll.options[idx].votes++;
  poll.voters.push(req.userId);
  db.prepare('UPDATE posts SET poll=? WHERE id=?').run(jstring(poll), row.id);
  recordActivity(req.userId, 'poll_vote', row.id);
  res.json({ poll });
});
router.post('/:id/report', requireAuth, (req, res) => {
  const { reason, details } = req.body || {};
  if (!reason) return res.status(400).json({ error: 'Reason required' });
  db.prepare('INSERT INTO reports VALUES (?,?,?,?,?,?,?,?)').run(uid('rpt_'), req.userId, 'post', req.params.id, String(reason), String(details || '').slice(0, 500), 'open', now());
  res.json({ reported: true });
});
router.post('/:id/hide', requireAuth, (req, res) => {
  setSetting(req.userId, `hidden_post_${req.params.id}`, true);
  res.json({ hidden: true });
});
router.post('/:id/not-interested', requireAuth, (req, res) => {
  setSetting(req.userId, `not_interested_${req.params.id}`, true);
  res.json({ ok: true });
});

// Collections
router.get('/me/collections', requireAuth, (req, res) => {
  const rows = db.prepare('SELECT * FROM collections WHERE user_id=? ORDER BY created_at ASC').all(req.userId)
    .map(c => ({ ...c, is_private: !!c.is_private, count: db.prepare('SELECT COUNT(*) c FROM saves WHERE collection_id=?').get(c.id).c }));
  res.json({ collections: rows });
});
router.post('/me/collections', requireAuth, (req, res) => {
  const name = String(req.body?.name || '').slice(0, 40);
  if (!name) return res.status(400).json({ error: 'Name required' });
  const id = uid('col_');
  db.prepare('INSERT INTO collections VALUES (?,?,?,?,?,?)').run(id, req.userId, name, String(req.body?.emoji || '🔖').slice(0, 8), req.body?.is_private === false ? 0 : 1, now());
  res.status(201).json({ collection: { id, name, emoji: req.body?.emoji || '🔖' } });
});
router.patch('/me/collections/:id', requireAuth, (req, res) => {
  const c = db.prepare('SELECT * FROM collections WHERE id=? AND user_id=?').get(req.params.id, req.userId);
  if (!c) return res.status(404).json({ error: 'Collection not found' });
  db.prepare('UPDATE collections SET name=?,emoji=?,is_private=? WHERE id=?')
    .run(req.body?.name ?? c.name, req.body?.emoji ?? c.emoji, req.body?.is_private === undefined ? c.is_private : (req.body.is_private ? 1 : 0), c.id);
  res.json({ ok: true });
});
router.delete('/me/collections/:id', requireAuth, (req, res) => {
  db.prepare('DELETE FROM collections WHERE id=? AND user_id=?').run(req.params.id, req.userId);
  res.json({ deleted: true });
});

// Hashtags
router.get('/hashtags/trending', optionalAuth, (req, res) => {
  const rows = db.prepare('SELECT * FROM hashtags ORDER BY trending_score DESC, post_count DESC LIMIT 30').all();
  res.json({ hashtags: rows });
});

export default router;
