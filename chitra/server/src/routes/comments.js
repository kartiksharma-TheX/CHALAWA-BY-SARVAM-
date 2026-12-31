import { Router } from 'express';
import { db, uid, now, notify, getSetting } from '../db.js';
import { requireAuth, optionalAuth } from '../auth.js';
import { listComments } from '../helpers.js';

const router = Router();

router.get('/post/:postId', optionalAuth, (req, res) => {
  res.json({ comments: listComments(req.params.postId, req.userId) });
});

router.post('/post/:postId', requireAuth, (req, res) => {
  const post = db.prepare('SELECT * FROM posts WHERE id=?').get(req.params.postId);
  if (!post) return res.status(404).json({ error: 'Post not found' });
  if (post.comments_disabled || post.who_can_comment === 'none') return res.status(403).json({ error: 'Comments are disabled' });
  const text = String(req.body?.text || '').trim().slice(0, 1000);
  if (!text) return res.status(400).json({ error: 'Comment text required' });
  const filters = getSetting(req.userId, 'keyword_filters', []);
  const settings = db.prepare("SELECT value FROM settings WHERE user_id=? AND key='keyword_filters'").get(post.user_id);
  const ownerFilters = settings ? JSON.parse(settings.value) : [];
  if ([...filters, ...ownerFilters].some(k => k && text.toLowerCase().includes(String(k).toLowerCase()))) {
    return res.status(400).json({ error: 'Comment contains a filtered word' });
  }
  const parentId = req.body?.parent_id || null;
  if (parentId && !db.prepare('SELECT 1 FROM comments WHERE id=? AND post_id=?').get(parentId, post.id)) {
    return res.status(400).json({ error: 'Invalid parent comment' });
  }
  const id = uid('cmt_');
  db.prepare('INSERT INTO comments (id,post_id,user_id,parent_id,text,created_at) VALUES (?,?,?,?,?,?)')
    .run(id, post.id, req.userId, parentId, text, now());
  const mentioned = [...text.matchAll(/@([a-z0-9._]{3,30})/gi)].map(m => m[1].toLowerCase());
  for (const uname of new Set(mentioned)) {
    const u = db.prepare('SELECT id FROM users WHERE username=?').get(uname);
    if (u) notify(u.id, req.userId, 'mention', post.id, `mentioned you in a comment: ${text.slice(0, 60)}`);
  }
  if (parentId) {
    const parent = db.prepare('SELECT user_id FROM comments WHERE id=?').get(parentId);
    notify(parent.user_id, req.userId, 'comment', post.id, 'replied to your comment');
  } else {
    notify(post.user_id, req.userId, 'comment', post.id, `commented: ${text.slice(0, 60)}`);
  }
  res.status(201).json({ comments: listComments(post.id, req.userId), comment_id: id });
});

router.patch('/:id', requireAuth, (req, res) => {
  const c = db.prepare('SELECT * FROM comments WHERE id=?').get(req.params.id);
  if (!c) return res.status(404).json({ error: 'Comment not found' });
  if (c.user_id !== req.userId) return res.status(403).json({ error: 'Not your comment' });
  db.prepare('UPDATE comments SET text=? WHERE id=?').run(String(req.body?.text || '').trim().slice(0, 1000), c.id);
  res.json({ comments: listComments(c.post_id, req.userId) });
});
router.delete('/:id', requireAuth, (req, res) => {
  const c = db.prepare('SELECT * FROM comments WHERE id=?').get(req.params.id);
  if (!c) return res.status(404).json({ error: 'Comment not found' });
  if (c.user_id !== req.userId) {
    const post = db.prepare('SELECT user_id FROM posts WHERE id=?').get(c.post_id);
    if (post.user_id !== req.userId) return res.status(403).json({ error: 'Not allowed' });
  }
  db.prepare('DELETE FROM comments WHERE id=?').run(c.id);
  res.json({ deleted: true, comments: listComments(c.post_id, req.userId) });
});
router.post('/:id/like', requireAuth, (req, res) => {
  const c = db.prepare('SELECT * FROM comments WHERE id=?').get(req.params.id);
  if (!c) return res.status(404).json({ error: 'Comment not found' });
  const liked = !!db.prepare('SELECT 1 FROM comment_likes WHERE comment_id=? AND user_id=?').get(c.id, req.userId);
  if (liked) db.prepare('DELETE FROM comment_likes WHERE comment_id=? AND user_id=?').run(c.id, req.userId);
  else db.prepare('INSERT INTO comment_likes VALUES (?,?,?)').run(c.id, req.userId, now());
  res.json({ liked: !liked, like_count: db.prepare('SELECT COUNT(*) c FROM comment_likes WHERE comment_id=?').get(c.id).c });
});
router.post('/:id/pin', requireAuth, (req, res) => {
  const c = db.prepare('SELECT c.*, p.user_id AS post_owner FROM comments c JOIN posts p ON p.id=c.post_id WHERE c.id=?').get(req.params.id);
  if (!c || c.post_owner !== req.userId) return res.status(403).json({ error: 'Only the post owner can pin comments' });
  db.prepare('UPDATE comments SET pinned = CASE WHEN pinned=1 THEN 0 ELSE 1 END WHERE id=?').run(c.id);
  res.json({ ok: true, comments: listComments(c.post_id, req.userId) });
});
router.post('/:id/hide', requireAuth, (req, res) => {
  const c = db.prepare('SELECT c.*, p.user_id AS post_owner FROM comments c JOIN posts p ON p.id=c.post_id WHERE c.id=?').get(req.params.id);
  if (!c || c.post_owner !== req.userId) return res.status(403).json({ error: 'Only the post owner can hide comments' });
  db.prepare('UPDATE comments SET hidden=? WHERE id=?').run(c.hidden ? 0 : 1, c.id);
  res.json({ hidden: !c.hidden, comments: listComments(c.post_id, req.userId) });
});
router.get('/me/mentions', requireAuth, (req, res) => {
  const rows = db.prepare("SELECT * FROM notifications WHERE user_id=? AND type='mention' ORDER BY created_at DESC LIMIT 50").all(req.userId);
  res.json({ mentions: rows });
});

export default router;
