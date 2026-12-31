import { Router } from 'express';
import { db, now, getSetting, setSetting } from '../db.js';
import { requireAuth, publicUser } from '../auth.js';

const router = Router();

router.get('/', requireAuth, (req, res) => {
  const limit = Math.min(100, Math.max(1, Number(req.query.limit) || 50));
  const offset = Math.max(0, Number(req.query.offset) || 0);
  const type = req.query.type;
  const rows = type
    ? db.prepare('SELECT * FROM notifications WHERE user_id=? AND type=? ORDER BY created_at DESC LIMIT ? OFFSET ?').all(req.userId, type, limit, offset)
    : db.prepare('SELECT * FROM notifications WHERE user_id=? ORDER BY created_at DESC LIMIT ? OFFSET ?').all(req.userId, limit, offset);
  const unread = db.prepare('SELECT COUNT(*) c FROM notifications WHERE user_id=? AND read=0').get(req.userId).c;
  res.json({
    unread_count: unread,
    notifications: rows.map(n => ({
      ...n, actor: n.actor_id ? publicUser(db.prepare('SELECT * FROM users WHERE id=?').get(n.actor_id), req.userId) : null,
    })),
  });
});
router.post('/read', requireAuth, (req, res) => {
  if (req.body?.id) db.prepare('UPDATE notifications SET read=1 WHERE id=? AND user_id=?').run(req.body.id, req.userId);
  else db.prepare('UPDATE notifications SET read=1 WHERE user_id=?').run(req.userId);
  res.json({ ok: true });
});
router.delete('/', requireAuth, (req, res) => {
  db.prepare('DELETE FROM notifications WHERE user_id=?').run(req.userId);
  res.json({ ok: true });
});
router.get('/settings', requireAuth, (req, res) => {
  const keys = ['push_likes', 'push_comments', 'push_follows', 'push_messages', 'push_stories', 'quiet_hours', 'quiet_start', 'quiet_end', 'dnd', 'group_notifications'];
  res.json({ settings: Object.fromEntries(keys.map(k => [k, getSetting(req.userId, k)])) });
});
router.patch('/settings', requireAuth, (req, res) => {
  for (const [k, v] of Object.entries(req.body || {})) setSetting(req.userId, k, v);
  res.json({ ok: true, settings: req.body || {} });
});

export default router;
