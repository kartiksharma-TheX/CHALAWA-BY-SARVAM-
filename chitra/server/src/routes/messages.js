import { Router } from 'express';
import { db, uid, now, jparse, jstring, notify } from '../db.js';
import { requireAuth, publicUser } from '../auth.js';
import { upload, filesToUrls, saveBase64DataUrl } from '../media.js';
import { sendToUser } from '../realtime.js';

const router = Router();

function conversationView(conv, viewerId) {
  const members = db.prepare('SELECT u.* FROM conversation_members cm JOIN users u ON u.id=cm.user_id WHERE cm.conversation_id=?').all(conv.id)
    .map(u => publicUser(u, viewerId));
  const memberRow = db.prepare('SELECT * FROM conversation_members WHERE conversation_id=? AND user_id=?').get(conv.id, viewerId);
  const last = db.prepare('SELECT * FROM messages WHERE conversation_id=? AND unsent=0 ORDER BY created_at DESC LIMIT 1').get(conv.id);
  const unread = db.prepare("SELECT COUNT(*) c FROM messages m JOIN conversation_members cm ON cm.conversation_id=m.conversation_id WHERE m.conversation_id=? AND m.sender_id!=? AND m.created_at > COALESCE(cm.last_read_at,'') AND cm.user_id=?").get(conv.id, viewerId, viewerId).c;
  const other = members.find(m => m.id !== viewerId) || members[0];
  return {
    id: conv.id, type: conv.type, title: conv.title || (other?.name || 'Chat'), avatar: conv.avatar || other?.avatar || '',
    members, pinned: !!memberRow?.pinned, muted: !!memberRow?.muted, archived: !!memberRow?.archived,
    unread_count: unread, last_read_at: memberRow?.last_read_at,
    disappearing_seconds: conv.disappearing_seconds || 0,
    last_message: last ? messageView(last, viewerId) : null,
    created_at: conv.created_at,
  };
}
function messageView(m, viewerId) {
  return {
    id: m.id, conversation_id: m.conversation_id, sender_id: m.sender_id,
    type: m.type, body: m.body, media: m.media, reply_to_id: m.reply_to_id,
    reactions: jparse(m.reactions, {}), unsent: !!m.unsent, created_at: m.created_at,
    mine: m.sender_id === viewerId,
  };
}
function canAccess(convId, userId) {
  return !!db.prepare('SELECT 1 FROM conversation_members WHERE conversation_id=? AND user_id=?').get(convId, userId);
}

router.get('/conversations', requireAuth, (req, res) => {
  const rows = db.prepare('SELECT c.* FROM conversations c JOIN conversation_members cm ON cm.conversation_id=c.id WHERE cm.user_id=? ORDER BY COALESCE((SELECT MAX(created_at) FROM messages WHERE conversation_id=c.id), c.created_at) DESC').all(req.userId);
  res.json({ conversations: rows.filter(c => req.query.archived === '1' ? db.prepare('SELECT archived FROM conversation_members WHERE conversation_id=? AND user_id=?').get(c.id, req.userId)?.archived : !db.prepare('SELECT archived FROM conversation_members WHERE conversation_id=? AND user_id=?').get(c.id, req.userId)?.archived).map(c => conversationView(c, req.userId)) });
});
router.post('/conversations', requireAuth, (req, res) => {
  const { user_id, user_ids, title, type, disappearing_seconds } = req.body || {};
  let ids = Array.isArray(user_ids) ? [...new Set(user_ids)] : (user_id ? [user_id] : []);
  ids = ids.filter(id => id && id !== req.userId && db.prepare('SELECT 1 FROM users WHERE id=?').get(id));
  if (type === 'direct' || (!type && ids.length === 1)) {
    const direct = db.prepare("SELECT c.* FROM conversations c JOIN conversation_members a ON a.conversation_id=c.id JOIN conversation_members b ON b.conversation_id=c.id WHERE c.type='direct' AND a.user_id=? AND b.user_id=?").get(req.userId, ids[0]);
    if (direct) return res.json({ conversation: conversationView(direct, req.userId), existing: true });
    if (!ids.length) return res.status(400).json({ error: 'Recipient required' });
    const whoCanDm = db.prepare("SELECT value FROM settings WHERE user_id=? AND key='who_can_dm'").get(ids[0]);
    const canDm = !whoCanDm || whoCanDm.value === '"everyone"' || (whoCanDm.value === '"followers"' && db.prepare('SELECT 1 FROM follows WHERE follower_id=? AND followee_id=?').get(req.userId, ids[0]));
    if (!canDm) {
      db.prepare('INSERT OR IGNORE INTO message_requests VALUES (?,?,?,?)').run(req.userId, ids[0], 'pending', now());
      notify(ids[0], req.userId, 'message_request', req.userId, 'sent you a message request');
      return res.status(403).json({ error: 'Message request sent. Waiting for approval.' });
    }
  }
  const id = uid('cnv_');
  const kind = type || (ids.length > 1 ? 'group' : 'direct');
  db.prepare('INSERT INTO conversations VALUES (?,?,?,?,?,?,?)').run(id, kind, String(title || '').slice(0, 60), '', req.userId, disappearing_seconds || 0, now());
  db.prepare("INSERT INTO conversation_members VALUES (?,?,'owner',0,0,0,NULL,?)").run(id, req.userId, now());
  for (const uidStr of ids) {
    db.prepare("INSERT OR IGNORE INTO conversation_members VALUES (?,?,'member',0,0,0,NULL,?)").run(id, uidStr, now());
  }
  res.status(201).json({ conversation: conversationView(db.prepare('SELECT * FROM conversations WHERE id=?').get(id), req.userId) });
});
router.get('/conversations/:id', requireAuth, (req, res) => {
  if (!canAccess(req.params.id, req.userId)) return res.status(403).json({ error: 'Not a member' });
  res.json({ conversation: conversationView(db.prepare('SELECT * FROM conversations WHERE id=?').get(req.params.id), req.userId) });
});
router.get('/conversations/:id/messages', requireAuth, (req, res) => {
  if (!canAccess(req.params.id, req.userId)) return res.status(403).json({ error: 'Not a member' });
  const limit = Math.min(100, Math.max(1, Number(req.query.limit) || 50));
  const offset = Math.max(0, Number(req.query.offset) || 0);
  const rows = db.prepare('SELECT * FROM messages WHERE conversation_id=? AND unsent=0 ORDER BY created_at DESC LIMIT ? OFFSET ?').all(req.params.id, limit, offset).reverse();
  db.prepare('UPDATE conversation_members SET last_read_at=? WHERE conversation_id=? AND user_id=?').run(now(), req.params.id, req.userId);
  res.json({ messages: rows.map(m => messageView(m, req.userId)) });
});
router.post('/conversations/:id/messages', requireAuth, upload.single('media'), (req, res) => {
  if (!canAccess(req.params.id, req.userId)) return res.status(403).json({ error: 'Not a member' });
  const b = req.body || {};
  let media = filesToUrls(req.files || [])[0] || '';
  if (!media && typeof b.media === 'string' && b.media.startsWith('data:')) media = saveBase64DataUrl(b.media, 'msg') || '';
  const body = String(b.body || '').slice(0, 4000);
  const type = b.type || (media ? 'image' : 'text');
  if (!body && !media) return res.status(400).json({ error: 'Message cannot be empty' });
  const id = uid('msg_');
  db.prepare('INSERT INTO messages VALUES (?,?,?,?,?,?,?,?,0,?)')
    .run(id, req.params.id, req.userId, type, body, media, b.reply_to_id || null, '{}', now());
  db.prepare('UPDATE conversation_members SET last_read_at=? WHERE conversation_id=? AND user_id=?').run(now(), req.params.id, req.userId);
  const msg = messageView(db.prepare('SELECT * FROM messages WHERE id=?').get(id), req.userId);
  const members = db.prepare('SELECT user_id FROM conversation_members WHERE conversation_id=?').all(req.params.id);
  for (const m of members) {
    if (m.user_id === req.userId) continue;
    sendToUser(m.user_id, { type: 'message', conversationId: req.params.id, message: { ...msg, mine: false } });
    notify(m.user_id, req.userId, 'message', req.params.id, body ? body.slice(0, 60) : 'sent a media message');
  }
  res.status(201).json({ message: msg });
});
router.post('/:id/react', requireAuth, (req, res) => {
  const m = db.prepare('SELECT * FROM messages WHERE id=?').get(req.params.id);
  if (!m || !canAccess(m.conversation_id, req.userId)) return res.status(404).json({ error: 'Message not found' });
  const reactions = jparse(m.reactions, {});
  const emoji = String(req.body?.emoji || '❤️').slice(0, 8);
  reactions[emoji] = reactions[emoji] || [];
  reactions[emoji] = reactions[emoji].includes(req.userId) ? reactions[emoji].filter(x => x !== req.userId) : [...reactions[emoji], req.userId];
  db.prepare('UPDATE messages SET reactions=? WHERE id=?').run(jstring(reactions), m.id);
  res.json({ reactions });
});
router.delete('/:id', requireAuth, (req, res) => {
  const m = db.prepare('SELECT * FROM messages WHERE id=?').get(req.params.id);
  if (!m || m.sender_id !== req.userId) return res.status(403).json({ error: 'Not your message' });
  db.prepare("UPDATE messages SET unsent=1, body='', media='' WHERE id=?").run(m.id);
  res.json({ unsent: true });
});
router.patch('/conversations/:id', requireAuth, (req, res) => {
  const row = db.prepare('SELECT * FROM conversation_members WHERE conversation_id=? AND user_id=?').get(req.params.id, req.userId);
  if (!row) return res.status(403).json({ error: 'Not a member' });
  const b = req.body || {};
  db.prepare('UPDATE conversation_members SET pinned=?,muted=?,archived=? WHERE conversation_id=? AND user_id=?')
    .run(b.pinned === undefined ? row.pinned : (b.pinned ? 1 : 0), b.muted === undefined ? row.muted : (b.muted ? 1 : 0), b.archived === undefined ? row.archived : (b.archived ? 1 : 0), req.params.id, req.userId);
  if (b.disappearing_seconds !== undefined) db.prepare('UPDATE conversations SET disappearing_seconds=? WHERE id=?').run(Number(b.disappearing_seconds) || 0, req.params.id);
  if (b.title !== undefined) db.prepare('UPDATE conversations SET title=? WHERE id=?').run(String(b.title).slice(0, 60), req.params.id);
  res.json({ conversation: conversationView(db.prepare('SELECT * FROM conversations WHERE id=?').get(req.params.id), req.userId) });
});
router.post('/conversations/:id/members', requireAuth, (req, res) => {
  const conv = db.prepare('SELECT * FROM conversations WHERE id=?').get(req.params.id);
  if (!conv || !canAccess(conv.id, req.userId)) return res.status(403).json({ error: 'Not allowed' });
  const id = String(req.body?.user_id || '');
  if (!db.prepare('SELECT 1 FROM users WHERE id=?').get(id)) return res.status(404).json({ error: 'User not found' });
  db.prepare("INSERT OR IGNORE INTO conversation_members VALUES (?,?,'member',0,0,0,NULL,?)").run(conv.id, id, now());
  res.json({ conversation: conversationView(conv, req.userId) });
});
router.delete('/conversations/:id', requireAuth, (req, res) => {
  db.prepare('DELETE FROM conversation_members WHERE conversation_id=? AND user_id=?').run(req.params.id, req.userId);
  const left = db.prepare('SELECT COUNT(*) c FROM conversation_members WHERE conversation_id=?').get(req.params.id).c;
  if (!left) db.prepare('DELETE FROM conversations WHERE id=?').run(req.params.id);
  res.json({ ok: true });
});
router.get('/requests', requireAuth, (req, res) => {
  const rows = db.prepare("SELECT u.*, r.created_at FROM message_requests r JOIN users u ON u.id=r.sender_id WHERE r.recipient_id=? AND r.status='pending' ORDER BY r.created_at DESC").all(req.userId);
  res.json({ requests: rows.map(u => publicUser(u, req.userId)) });
});
router.post('/requests/:userId/:action', requireAuth, (req, res) => {
  const action = req.params.action;
  if (!['accept', 'decline'].includes(action)) return res.status(400).json({ error: 'Invalid action' });
  db.prepare('UPDATE message_requests SET status=? WHERE sender_id=? AND recipient_id=?').run(action === 'accept' ? 'accepted' : 'declined', req.params.userId, req.userId);
  res.json({ status: action });
});
router.get('/search', requireAuth, (req, res) => {
  const q = `%${String(req.query.q || '')}%`;
  const rows = db.prepare('SELECT * FROM messages WHERE body LIKE ? AND conversation_id IN (SELECT conversation_id FROM conversation_members WHERE user_id=?) AND unsent=0 ORDER BY created_at DESC LIMIT 50').all(q, req.userId);
  res.json({ messages: rows.map(m => messageView(m, req.userId)) });
});
router.post('/typing', requireAuth, (req, res) => {
  const conv = db.prepare('SELECT * FROM conversation_members WHERE conversation_id=? AND user_id=?').get(req.body?.conversation_id, req.userId);
  if (conv) for (const m of db.prepare('SELECT user_id FROM conversation_members WHERE conversation_id=?').all(req.body.conversation_id)) {
    if (m.user_id !== req.userId) sendToUser(m.user_id, { type: 'typing', from: req.userId, conversationId: req.body.conversation_id });
  }
  res.json({ ok: true });
});

export default router;
