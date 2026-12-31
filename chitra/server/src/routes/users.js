import { Router } from 'express';
import { db, uid, now, jparse, jstring, notify, getSetting, setSetting, isFollowing, canViewProfile } from '../db.js';
import { optionalAuth, requireAuth, publicUser } from '../auth.js';
import { paginate, recordActivity } from '../helpers.js';

const router = Router();

router.get('/:username', optionalAuth, (req, res) => {
  const user = db.prepare('SELECT * FROM users WHERE username=? OR id=?').get(req.params.username.toLowerCase(), req.params.username);
  if (!user) return res.status(404).json({ error: 'User not found' });
  if (!canViewProfile(req.userId, user.id)) return res.status(403).json({ error: 'This account is private' });
  const profile = publicUser(user, req.userId);
  const blocked = req.userId ? !!db.prepare('SELECT 1 FROM blocks WHERE blocker_id=? AND blocked_id=?').get(req.userId, user.id) : false;
  const muting = req.userId ? !!db.prepare('SELECT 1 FROM mutes WHERE user_id=? AND muted_id=?').get(req.userId, user.id) : false;
  const restricted = req.userId ? !!db.prepare('SELECT 1 FROM restrictions WHERE user_id=? AND restricted_id=?').get(req.userId, user.id) : false;
  const closeFriend = req.userId ? !!db.prepare('SELECT 1 FROM follows WHERE follower_id=? AND followee_id=? AND close_friend=1').get(user.id, req.userId) : false;
  const highlights = db.prepare('SELECT * FROM highlights WHERE user_id=? ORDER BY created_at DESC').all(user.id)
    .map(h => ({ id: h.id, title: h.title, cover: h.cover, story_ids: jparse(h.story_ids, []), created_at: h.created_at }));
  const activeStories = db.prepare('SELECT id,media,caption,created_at FROM stories WHERE user_id=? AND archived=0 AND expires_at>? ORDER BY created_at DESC').all(user.id, now());
  const pinned = db.prepare('SELECT * FROM posts WHERE user_id=? AND pinned=1 AND archived=0 AND is_draft=0').all(user.id);
  res.json({ ...profile, blocked, muting, restricted, close_friend: closeFriend, highlights, active_stories: activeStories, pinned_count: pinned.length,
    settings: req.userId === user.id ? Object.fromEntries(db.prepare('SELECT key,value FROM settings WHERE user_id=?').all(user.id).map(r => [r.key, jparse(r.value)])) : undefined });
});

router.get('/:id/followers', optionalAuth, (req, res) => {
  const { limit, offset } = paginate(req);
  const rows = db.prepare('SELECT u.* FROM follows f JOIN users u ON u.id=f.follower_id WHERE f.followee_id=? ORDER BY f.created_at DESC LIMIT ? OFFSET ?').all(req.params.id, limit, offset);
  res.json({ users: rows.map(u => publicUser(u, req.userId)) });
});
router.get('/:id/following', optionalAuth, (req, res) => {
  const { limit, offset } = paginate(req);
  const rows = db.prepare('SELECT u.* FROM follows f JOIN users u ON u.id=f.followee_id WHERE f.follower_id=? ORDER BY f.created_at DESC LIMIT ? OFFSET ?').all(req.params.id, limit, offset);
  res.json({ users: rows.map(u => publicUser(u, req.userId)) });
});
router.get('/:id/mutuals', optionalAuth, (req, res) => {
  if (!req.userId) return res.json({ users: [] });
  const rows = db.prepare('SELECT u.* FROM follows a JOIN follows b ON a.followee_id=b.followee_id JOIN users u ON u.id=b.followee_id WHERE a.follower_id=? AND b.follower_id=? AND a.followee_id!=? LIMIT 20').all(req.userId, req.params.id, req.userId);
  res.json({ users: rows.map(u => publicUser(u, req.userId)) });
});

router.post('/:id/follow', requireAuth, (req, res) => {
  if (req.params.id === req.userId) return res.status(400).json({ error: 'Cannot follow yourself' });
  const target = db.prepare('SELECT * FROM users WHERE id=?').get(req.params.id);
  if (!target) return res.status(404).json({ error: 'User not found' });
  if (target.private) {
    db.prepare('INSERT OR IGNORE INTO message_requests (sender_id,recipient_id,status,created_at) VALUES (?,?,?,?)').run(req.userId, target.id, 'pending', now());
    notify(target.id, req.userId, 'follow_request', req.userId, 'requested to follow you');
    return res.json({ status: 'requested' });
  }
  const exists = isFollowing(req.userId, target.id);
  if (exists) {
    db.prepare('DELETE FROM follows WHERE follower_id=? AND followee_id=?').run(req.userId, target.id);
    return res.json({ status: 'unfollowed', following: false });
  }
  db.prepare('INSERT INTO follows (follower_id,followee_id,close_friend,created_at) VALUES (?,?,0,?)').run(req.userId, target.id, now());
  notify(target.id, req.userId, 'follow', req.userId, 'started following you');
  recordActivity(req.userId, 'follow', target.id);
  res.json({ status: 'followed', following: true });
});
router.post('/:id/close-friend', requireAuth, (req, res) => {
  const r = db.prepare('SELECT * FROM follows WHERE follower_id=? AND followee_id=?').get(req.userId, req.params.id);
  if (!r) return res.status(400).json({ error: 'Follow this account first' });
  const value = req.body?.close_friend === undefined ? (r.close_friend ? 0 : 1) : (req.body.close_friend ? 1 : 0);
  db.prepare('UPDATE follows SET close_friend=? WHERE follower_id=? AND followee_id=?').run(value, req.userId, req.params.id);
  res.json({ close_friend: !!value });
});
router.get('/me/close-friends', requireAuth, (req, res) => {
  const rows = db.prepare('SELECT u.* FROM follows f JOIN users u ON u.id=f.followee_id WHERE f.follower_id=? AND f.close_friend=1').all(req.userId);
  res.json({ users: rows.map(u => publicUser(u, req.userId)) });
});

router.get('/me/follow-requests', requireAuth, (req, res) => {
  const rows = db.prepare("SELECT u.* FROM message_requests r JOIN users u ON u.id=r.sender_id WHERE r.recipient_id=? AND r.status='pending'").all(req.userId);
  res.json({ requests: rows.map(u => publicUser(u, req.userId)) });
});
router.post('/:id/follow-request/:action', requireAuth, (req, res) => {
  const action = req.params.action;
  if (!['accept', 'decline'].includes(action)) return res.status(400).json({ error: 'Invalid action' });
  db.prepare('UPDATE message_requests SET status=? WHERE sender_id=? AND recipient_id=?').run(action === 'accept' ? 'accepted' : 'declined', req.params.id, req.userId);
  if (action === 'accept') {
    db.prepare('INSERT OR IGNORE INTO follows (follower_id,followee_id,created_at) VALUES (?,?,?)').run(req.params.id, req.userId, now());
    notify(req.params.id, req.userId, 'follow', req.userId, 'accepted your follow request');
  }
  res.json({ status: action });
});

router.post('/:id/block', requireAuth, (req, res) => {
  if (req.params.id === req.userId) return res.status(400).json({ error: 'Cannot block yourself' });
  db.prepare('INSERT OR IGNORE INTO blocks (blocker_id,blocked_id,created_at) VALUES (?,?,?)').run(req.userId, req.params.id, now());
  db.prepare('DELETE FROM follows WHERE (follower_id=? AND followee_id=?) OR (follower_id=? AND followee_id=?)').run(req.userId, req.params.id, req.params.id, req.userId);
  res.json({ blocked: true });
});
router.delete('/:id/block', requireAuth, (req, res) => {
  db.prepare('DELETE FROM blocks WHERE blocker_id=? AND blocked_id=?').run(req.userId, req.params.id);
  res.json({ blocked: false });
});
router.get('/me/blocked', requireAuth, (req, res) => {
  const rows = db.prepare('SELECT u.* FROM blocks b JOIN users u ON u.id=b.blocked_id WHERE b.blocker_id=?').all(req.userId);
  res.json({ users: rows.map(u => publicUser(u, req.userId)) });
});
router.post('/:id/mute', requireAuth, (req, res) => {
  const muted = !!db.prepare('SELECT 1 FROM mutes WHERE user_id=? AND muted_id=?').get(req.userId, req.params.id);
  if (muted) db.prepare('DELETE FROM mutes WHERE user_id=? AND muted_id=?').run(req.userId, req.params.id);
  else db.prepare('INSERT INTO mutes VALUES (?,?,?)').run(req.userId, req.params.id, now());
  res.json({ muted: !muted });
});
router.post('/:id/restrict', requireAuth, (req, res) => {
  const restricted = !!db.prepare('SELECT 1 FROM restrictions WHERE user_id=? AND restricted_id=?').get(req.userId, req.params.id);
  if (restricted) db.prepare('DELETE FROM restrictions WHERE user_id=? AND restricted_id=?').run(req.userId, req.params.id);
  else db.prepare('INSERT INTO restrictions VALUES (?,?,?)').run(req.userId, req.params.id, now());
  res.json({ restricted: !restricted });
});
router.get('/me/muted', requireAuth, (req, res) => {
  const rows = db.prepare('SELECT u.* FROM mutes m JOIN users u ON u.id=m.muted_id WHERE m.user_id=?').all(req.userId);
  res.json({ users: rows.map(u => publicUser(u, req.userId)) });
});

router.post('/:id/report', requireAuth, (req, res) => {
  const { reason, details } = req.body || {};
  if (!reason) return res.status(400).json({ error: 'Reason required' });
  db.prepare('INSERT INTO reports VALUES (?,?,?,?,?,?,?,?)').run(uid('rpt_'), req.userId, 'user', req.params.id, String(reason), String(details || '').slice(0, 500), 'open', now());
  res.status(201).json({ reported: true });
});

router.post('/me/presence', requireAuth, (req, res) => {
  db.prepare('UPDATE users SET last_seen=? WHERE id=?').run(req.body?.online ? now() : null, req.userId);
  res.json({ ok: true });
});
router.post('/me/badge', requireAuth, (req, res) => {
  const badge = String(req.body?.badge || '').slice(0, 24);
  db.prepare('UPDATE users SET badge=? WHERE id=?').run(badge, req.userId);
  res.json({ badge });
});

export default router;
