import { Router } from 'express';
import crypto from 'node:crypto';
import { db, uid, now, jparse, jstring, notify, setSetting, getSetting } from '../db.js';
import { optionalAuth, requireAuth, publicUser } from '../auth.js';
import { hydratePost } from '../helpers.js';

const router = Router();

// --- Circles (communities) ---
router.get('/circles', optionalAuth, (req, res) => {
  const rows = db.prepare('SELECT * FROM circles ORDER BY created_at DESC LIMIT 50').all().map(c => ({
    ...c, rules: jparse(c.rules, []), is_private: !!c.is_private,
    creator: publicUser(db.prepare('SELECT * FROM users WHERE id=?').get(c.creator_id), req.userId),
    members_count: db.prepare('SELECT COUNT(*) c FROM circle_members WHERE circle_id=?').get(c.id).c,
    joined: req.userId ? !!db.prepare('SELECT 1 FROM circle_members WHERE circle_id=? AND user_id=?').get(c.id, req.userId) : false,
  }));
  res.json({ circles: rows });
});
router.post('/circles', requireAuth, (req, res) => {
  const name = String(req.body?.name || '').slice(0, 50);
  if (!name) return res.status(400).json({ error: 'Name required' });
  const id = uid('cir_');
  db.prepare('INSERT INTO circles VALUES (?,?,?,?,?,?,?,?)').run(id, name, String(req.body?.description || '').slice(0, 300), String(req.body?.emoji || '✨').slice(0, 8), req.userId, jstring(req.body?.rules || []), req.body?.is_private ? 1 : 0, now());
  db.prepare('INSERT INTO circle_members VALUES (?,?,?,?)').run(id, req.userId, 'owner', now());
  res.status(201).json({ circle: db.prepare('SELECT * FROM circles WHERE id=?').get(id) });
});
router.post('/circles/:id/join', requireAuth, (req, res) => {
  if (!db.prepare('SELECT 1 FROM circles WHERE id=?').get(req.params.id)) return res.status(404).json({ error: 'Circle not found' });
  const exists = db.prepare('SELECT 1 FROM circle_members WHERE circle_id=? AND user_id=?').get(req.params.id, req.userId);
  if (exists) db.prepare('DELETE FROM circle_members WHERE circle_id=? AND user_id=?').run(req.params.id, req.userId);
  else db.prepare('INSERT INTO circle_members VALUES (?,?,?,?)').run(req.params.id, req.userId, 'member', now());
  res.json({ joined: !exists });
});
router.get('/circles/:id/members', optionalAuth, (req, res) => {
  const rows = db.prepare('SELECT u.* FROM circle_members cm JOIN users u ON u.id=cm.user_id WHERE cm.circle_id=?').all(req.params.id);
  res.json({ members: rows.map(u => publicUser(u, req.userId)) });
});
router.delete('/circles/:id', requireAuth, (req, res) => {
  db.prepare('DELETE FROM circles WHERE id=? AND creator_id=?').run(req.params.id, req.userId);
  res.json({ deleted: true });
});

// --- Challenges ---
router.get('/challenges', optionalAuth, (req, res) => {
  const rows = db.prepare('SELECT * FROM challenges ORDER BY created_at DESC LIMIT 30').all().map(c => ({
    ...c, entries: db.prepare('SELECT COUNT(*) c FROM posts WHERE hashtags LIKE ?').get(`%"${c.hashtag.toLowerCase()}"%`).c,
  }));
  res.json({ challenges: rows });
});
router.post('/challenges', requireAuth, (req, res) => {
  const { title, description, hashtag, days, emoji } = req.body || {};
  if (!title || !hashtag) return res.status(400).json({ error: 'title and hashtag required' });
  const id = uid('chl_');
  const start = now();
  const end = new Date(Date.now() + (Number(days) || 7) * 86400000).toISOString();
  db.prepare('INSERT INTO challenges VALUES (?,?,?,?,?,?,?,?,?)').run(id, String(title).slice(0, 80), String(description || '').slice(0, 300), String(emoji || '🏆').slice(0, 8), String(hashtag).replace(/^#/, '').toLowerCase(), start, end, req.userId, start);
  res.status(201).json({ challenge: db.prepare('SELECT * FROM challenges WHERE id=?').get(id) });
});
router.post('/challenges/:id/join', requireAuth, (req, res) => {
  const c = db.prepare('SELECT * FROM challenges WHERE id=?').get(req.params.id);
  if (!c) return res.status(404).json({ error: 'Challenge not found' });
  setSetting(req.userId, `joined_challenge_${c.id}`, true);
  res.json({ joined: true, hashtag: c.hashtag });
});

// --- Broadcast channels ---
router.get('/broadcasts', optionalAuth, (req, res) => {
  const rows = db.prepare('SELECT * FROM broadcasts ORDER BY created_at DESC LIMIT 30').all().map(b => ({
    ...b, owner: publicUser(db.prepare('SELECT * FROM users WHERE id=?').get(b.owner_id), req.userId),
    posts: db.prepare('SELECT * FROM broadcast_posts WHERE broadcast_id=? ORDER BY created_at DESC LIMIT 20').all(b.id),
    followers_count: (jparse(getSetting(b.owner_id, `broadcast_followers_${b.id}`, []), []) || []).length,
    following: (jparse(getSetting(req.userId, 'broadcast_following', []), []) || []).includes(b.id),
  }));
  res.json({ broadcasts: rows });
});
router.post('/broadcasts', requireAuth, (req, res) => {
  const name = String(req.body?.name || '').slice(0, 60);
  if (!name) return res.status(400).json({ error: 'Name required' });
  const id = uid('brc_');
  db.prepare('INSERT INTO broadcasts VALUES (?,?,?,?,?,?)').run(id, req.userId, name, String(req.body?.description || '').slice(0, 200), String(req.body?.emoji || '📣').slice(0, 8), now());
  res.status(201).json({ broadcast: db.prepare('SELECT * FROM broadcasts WHERE id=?').get(id) });
});
router.post('/broadcasts/:id/follow', requireAuth, (req, res) => {
  const list = getSetting(req.userId, 'broadcast_following', []) || [];
  const following = list.includes(req.params.id);
  setSetting(req.userId, 'broadcast_following', following ? list.filter(x => x !== req.params.id) : [...list, req.params.id]);
  const channel = db.prepare('SELECT owner_id FROM broadcasts WHERE id=?').get(req.params.id);
  if (channel) {
    const followers = getSetting(channel.owner_id, `broadcast_followers_${req.params.id}`, []) || [];
    setSetting(channel.owner_id, `broadcast_followers_${req.params.id}`,
      following ? followers.filter(x => x !== req.userId) : [...new Set([...followers, req.userId])]);
  }
  res.json({ following: !following });
});
router.post('/broadcasts/:id/posts', requireAuth, (req, res) => {
  const b = db.prepare('SELECT * FROM broadcasts WHERE id=? AND owner_id=?').get(req.params.id, req.userId);
  if (!b) return res.status(403).json({ error: 'Only the channel owner can post' });
  const text = String(req.body?.text || '').slice(0, 1000);
  if (!text) return res.status(400).json({ error: 'Text required' });
  const id = uid('brp_');
  db.prepare("INSERT INTO broadcast_posts VALUES (?,?,?,'{}',?)").run(id, b.id, text, now());
  res.status(201).json({ post: db.prepare('SELECT * FROM broadcast_posts WHERE id=?').get(id) });
});
router.post('/broadcasts/:id/posts/:postId/react', requireAuth, (req, res) => {
  const p = db.prepare('SELECT * FROM broadcast_posts WHERE id=? AND broadcast_id=?').get(req.params.postId, req.params.id);
  if (!p) return res.status(404).json({ error: 'Broadcast post not found' });
  const reactions = jparse(p.reactions, {});
  const emoji = String(req.body?.emoji || '❤️').slice(0, 8);
  reactions[emoji] = (reactions[emoji] || 0) + 1;
  db.prepare('UPDATE broadcast_posts SET reactions=? WHERE id=?').run(jstring(reactions), p.id);
  res.json({ reactions });
});

// --- Local map / events ---
router.get('/map', optionalAuth, (req, res) => {
  const rows = db.prepare("SELECT * FROM posts WHERE location!='' AND is_draft=0 AND archived=0 ORDER BY created_at DESC LIMIT 60").all();
  const spots = {};
  for (const p of rows) {
    const key = p.location;
    if (!spots[key]) spots[key] = { location: key, posts: [], count: 0 };
    spots[key].posts.push(hydratePost(p, req.userId));
    spots[key].count++;
  }
  res.json({ spots: Object.values(spots) });
});
router.get('/events', (_req, res) => {
  res.json({ events: db.prepare('SELECT * FROM challenges ORDER BY starts_at DESC LIMIT 20').all() });
});

// --- QR friend codes / referral / link-in-bio ---
router.get('/qr/:username', optionalAuth, (req, res) => {
  const u = db.prepare('SELECT * FROM users WHERE username=?').get(String(req.params.username).toLowerCase());
  if (!u) return res.status(404).json({ error: 'User not found' });
  const token = crypto.createHmac('sha256', 'chitra-qr').update(`${u.id}:${Date.now()}`).digest('hex').slice(0, 16);
  const code = `CHITRA-${u.username.toUpperCase()}-${token.slice(0, 8)}`;
  res.json({ code, uri: `chitra://add/${u.username}?c=${token}`, user: publicUser(u, req.userId) });
});
router.post('/qr/redeem', requireAuth, (req, res) => {
  const username = String(req.body?.username || '').replace(/^@/, '').toLowerCase();
  const u = db.prepare('SELECT * FROM users WHERE username=?').get(username);
  if (!u || u.id === req.userId) return res.status(404).json({ error: 'User not found' });
  res.json({ user: publicUser(u, req.userId) });
});
router.get('/referral', requireAuth, (req, res) => {
  const code = `CHITRA-${req.user.username.toUpperCase()}-2026`;
  const invited = getSetting(req.userId, 'referral_count', 0);
  res.json({ code, link: `https://chitra.app/join?ref=${code}`, invited, badge: invited >= 5 ? 'Ambassador' : invited >= 1 ? 'Connector' : 'Newcomer' });
});
router.get('/link-in-bio/:username', (req, res) => {
  const u = db.prepare('SELECT * FROM users WHERE username=?').get(String(req.params.username).toLowerCase());
  if (!u) return res.status(404).json({ error: 'User not found' });
  res.json({ profile: publicUser(u), links: jparse(u.link_in_bio, []) });
});

// --- Custom status / mood / reminders / misc ---
router.post('/status', requireAuth, (req, res) => {
  const status_text = String(req.body?.status_text || '').slice(0, 100);
  const expires = req.body?.expires_hours ? new Date(Date.now() + Number(req.body.expires_hours) * 3600000).toISOString() : null;
  db.prepare('UPDATE users SET status_text=? WHERE id=?').run(status_text, req.userId);
  setSetting(req.userId, 'status_expires_at', expires);
  res.json({ status_text, expires_at: expires });
});
router.get('/moods', (_req, res) => {
  res.json({ moods: ['happy', 'chill', 'hyper', 'moody', 'grateful', 'dreamy', 'bold', 'cozy', 'adventurous', 'focused', 'nostalgic', ' Romantic'].map(m => m.trim().toLowerCase()) });
});
router.get('/health', (_req, res) => {
  res.json({ status: 'ok', app: 'Chitra', version: '1.0.0', time: now(), users: db.prepare('SELECT COUNT(*) c FROM users').get().c, posts: db.prepare('SELECT COUNT(*) c FROM posts').get().c });
});
router.get('/feature-catalog', (_req, res) => {
  res.json({ app: 'Chitra', tagline: 'Every moment, your story.', features: 120 });
});

export default router;
