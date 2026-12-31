import { Router } from 'express';
import crypto from 'node:crypto';
import { db, uid, now, hashPassword, verifyPassword, setSetting, getSetting } from '../db.js';
import { createToken, revokeToken, requireAuth, publicUser, getBearer } from '../auth.js';
import { recordActivity } from '../helpers.js';

const router = Router();

// Simple in-memory rate limiter for auth endpoints
const attempts = new Map();
function checkRate(key) {
  const entry = attempts.get(key) || { count: 0, at: Date.now() };
  if (Date.now() - entry.at > 15 * 60 * 1000) { entry.count = 0; entry.at = Date.now(); }
  entry.count++;
  attempts.set(key, entry);
  return entry.count <= 30;
}

function totpCode(secret, step = Math.floor(Date.now() / 30000)) {
  const key = Buffer.from(secret, 'hex');
  const msg = Buffer.alloc(8);
  msg.writeBigUInt64BE(BigInt(step));
  const hmac = crypto.createHmac('sha1', key).update(msg).digest();
  const off = hmac[hmac.length - 1] & 0x0f;
  const code = (hmac.readUInt32BE(off) & 0x7fffffff) % 1000000;
  return String(code).padStart(6, '0');
}

router.post('/register', (req, res) => {
  const { username, name, email, phone, password, invite_code } = req.body || {};
  if (!checkRate(req.ip || 'local')) return res.status(429).json({ error: 'Too many attempts. Try again later.' });
  if (!username || !name || !password) return res.status(400).json({ error: 'username, name and password are required' });
  const uname = String(username).toLowerCase().replace(/[^a-z0-9._]/g, '');
  if (uname.length < 3 || uname.length > 30) return res.status(400).json({ error: 'Username must be 3-30 letters, numbers, dots or underscores' });
  if (String(password).length < 6) return res.status(400).json({ error: 'Password must be at least 6 characters' });
  if (db.prepare('SELECT 1 FROM users WHERE username=?').get(uname)) return res.status(409).json({ error: 'Username already taken' });
  if (email && db.prepare('SELECT 1 FROM users WHERE email=?').get(String(email).toLowerCase())) return res.status(409).json({ error: 'Email already registered' });
  const id = uid('usr_');
  db.prepare(`INSERT INTO users (id,username,name,email,phone,password_hash,created_at,last_seen)
              VALUES (?,?,?,?,?,?,?,?)`)
    .run(id, uname, String(name).slice(0, 60), email ? String(email).toLowerCase() : null,
      phone ? String(phone).slice(0, 30) : null, hashPassword(String(password)), now(), now());
  setSetting(id, 'theme', 'system');
  setSetting(id, 'accent', 'violet');
  setSetting(id, 'font_scale', 1);
  setSetting(id, 'haptics', true);
  setSetting(id, 'show_activity', true);
  setSetting(id, 'hide_like_counts', false);
  setSetting(id, 'who_can_dm', 'everyone');
  setSetting(id, 'who_can_comment', 'everyone');
  setSetting(id, 'allow_mentions', 'everyone');
  setSetting(id, 'sensitive_content', 'blur');
  setSetting(id, 'data_saver', false);
  setSetting(id, 'autoplay', true);
  setSetting(id, 'quiet_hours', false);
  setSetting(id, 'push_likes', true);
  setSetting(id, 'push_comments', true);
  setSetting(id, 'push_follows', true);
  setSetting(id, 'push_messages', true);
  setSetting(id, 'keyword_filters', []);
  setSetting(id, 'language', 'en');
  setSetting(id, 'feed_mode', 'for_you');
  if (invite_code) setSetting(id, 'invited_by', invite_code);
  db.prepare('INSERT INTO collections (id,user_id,name,emoji,is_private,created_at) VALUES (?,?,?,?,1,?)')
    .run(uid('col_'), id, 'Favorites', '❤️', now());
  const token = createToken(id, req.headers['user-agent'] || 'mobile');
  recordActivity(id, 'signup');
  res.status(201).json({ token, user: publicUser(db.prepare('SELECT * FROM users WHERE id=?').get(id), id) });
});

router.post('/login', (req, res) => {
  const { identifier, username, email, password, device } = req.body || {};
  if (!checkRate(req.ip || 'local')) return res.status(429).json({ error: 'Too many attempts. Try again later.' });
  const idVal = String(identifier || username || email || '').toLowerCase().trim();
  const user = db.prepare('SELECT * FROM users WHERE username=? OR email=? OR phone=?').get(idVal, idVal, idVal);
  if (!user || !verifyPassword(String(password || ''), user.password_hash)) {
    return res.status(401).json({ error: 'Invalid credentials' });
  }
  if (!user.is_active) return res.status(403).json({ error: 'Account deactivated' });
  if (user.two_factor_enabled) {
    const ticket = uid('2fa_');
    twoFactorTickets.set(ticket, { userId: user.id, at: Date.now() });
    return res.json({ two_factor_required: true, ticket });
  }
  const deviceName = device || req.headers['user-agent'] || 'mobile';
  const token = createToken(user.id, deviceName);
  db.prepare('UPDATE users SET last_seen=? WHERE id=?').run(now(), user.id);
  db.prepare('INSERT INTO login_alerts (id,user_id,device,ip,created_at) VALUES (?,?,?,?,?)')
    .run(uid('lga_'), user.id, String(deviceName).slice(0, 120), req.ip || '', now());
  recordActivity(user.id, 'login');
  res.json({ token, user: publicUser(user, user.id) });
});

const twoFactorTickets = new Map();
router.post('/verify-2fa', (req, res) => {
  const { ticket, code } = req.body || {};
  const entry = twoFactorTickets.get(ticket);
  if (!entry || Date.now() - entry.at > 5 * 60 * 1000) return res.status(400).json({ error: 'Expired or invalid ticket' });
  const user = db.prepare('SELECT * FROM users WHERE id=?').get(entry.userId);
  if (!user || totpCode(user.two_factor_secret) !== String(code || '').trim()) {
    return res.status(401).json({ error: 'Incorrect authentication code' });
  }
  twoFactorTickets.delete(ticket);
  const token = createToken(user.id, req.headers['user-agent'] || 'mobile');
  res.json({ token, user: publicUser(user, user.id) });
});

router.post('/2fa/setup', requireAuth, (req, res) => {
  const secret = crypto.randomBytes(10).toString('hex');
  db.prepare('UPDATE users SET two_factor_secret=? WHERE id=?').run(secret, req.userId);
  const uri = `otpauth://totp/Chitra:${req.user.username}?secret=${secret}&issuer=Chitra`;
  res.json({ secret, uri, code: totpCode(secret) });
});
router.post('/2fa/enable', requireAuth, (req, res) => {
  if (!req.user.two_factor_secret || totpCode(req.user.two_factor_secret) !== String(req.body?.code || '').trim()) {
    return res.status(400).json({ error: 'Invalid code' });
  }
  db.prepare('UPDATE users SET two_factor_enabled=1 WHERE id=?').run(req.userId);
  res.json({ two_factor_enabled: true });
});
router.post('/2fa/disable', requireAuth, (req, res) => {
  db.prepare('UPDATE users SET two_factor_enabled=0, two_factor_secret=NULL WHERE id=?').run(req.userId);
  res.json({ two_factor_enabled: false });
});

router.post('/logout', requireAuth, (req, res) => {
  revokeToken(getBearer(req));
  res.json({ ok: true });
});
router.post('/logout-all', requireAuth, (req, res) => {
  db.prepare('DELETE FROM sessions WHERE user_id=?').run(req.userId);
  res.json({ ok: true });
});
router.get('/sessions', requireAuth, (req, res) => {
  const rows = db.prepare('SELECT id,device,created_at,expires_at FROM sessions WHERE user_id=? ORDER BY created_at DESC').all(req.userId);
  res.json({ sessions: rows.map(r => ({ ...r, current: r.id === db.prepare('SELECT id FROM sessions WHERE token_hash=?').get(crypto.createHash('sha256').update(getBearer(req)).digest('hex'))?.id })) });
});
router.delete('/sessions/:id', requireAuth, (req, res) => {
  db.prepare('DELETE FROM sessions WHERE id=? AND user_id=?').run(req.params.id, req.userId);
  res.json({ ok: true });
});
router.get('/login-alerts', requireAuth, (req, res) => {
  res.json({ alerts: db.prepare('SELECT * FROM login_alerts WHERE user_id=? ORDER BY created_at DESC LIMIT 30').all(req.userId) });
});

router.get('/me', requireAuth, (req, res) => {
  res.json({ user: publicUser(req.user, req.userId), settings: Object.fromEntries(db.prepare('SELECT key,value FROM settings WHERE user_id=?').all(req.userId).map(r => [r.key, JSON.parse(r.value)])) });
});
router.patch('/me', requireAuth, (req, res) => {
  const allowed = ['name', 'bio', 'website', 'location', 'pronouns', 'category', 'avatar', 'cover', 'status_text', 'link_in_bio', 'badge', 'email', 'phone'];
  const fields = [];
  const values = [];
  for (const key of allowed) {
    if (req.body[key] !== undefined) {
      fields.push(`${key}=?`);
      values.push(key === 'link_in_bio' ? JSON.stringify(req.body[key]) : req.body[key]);
    }
  }
  if (fields.length) {
    values.push(req.userId);
    db.prepare(`UPDATE users SET ${fields.join(',')} WHERE id=?`).run(...values);
    recordActivity(req.userId, 'profile_edit');
  }
  res.json({ user: publicUser(db.prepare('SELECT * FROM users WHERE id=?').get(req.userId), req.userId) });
});
router.patch('/username', requireAuth, (req, res) => {
  const uname = String(req.body?.username || '').toLowerCase().replace(/[^a-z0-9._]/g, '');
  if (uname.length < 3 || uname.length > 30) return res.status(400).json({ error: 'Invalid username' });
  if (db.prepare('SELECT 1 FROM users WHERE username=? AND id!=?').get(uname, req.userId)) return res.status(409).json({ error: 'Username taken' });
  db.prepare('UPDATE users SET username=? WHERE id=?').run(uname, req.userId);
  res.json({ user: publicUser(db.prepare('SELECT * FROM users WHERE id=?').get(req.userId), req.userId) });
});
router.post('/password', requireAuth, (req, res) => {
  const { current_password, new_password } = req.body || {};
  if (!verifyPassword(String(current_password || ''), req.user.password_hash)) return res.status(400).json({ error: 'Current password incorrect' });
  if (String(new_password || '').length < 6) return res.status(400).json({ error: 'New password too short' });
  db.prepare('UPDATE users SET password_hash=? WHERE id=?').run(hashPassword(String(new_password)), req.userId);
  res.json({ ok: true });
});
router.post('/deactivate', requireAuth, (req, res) => {
  db.prepare('UPDATE users SET is_active=0 WHERE id=?').run(req.userId);
  res.json({ ok: true });
});
router.post('/reactivate', (req, res) => {
  const { identifier, password } = req.body || {};
  const idVal = String(identifier || '').toLowerCase();
  const user = db.prepare('SELECT * FROM users WHERE (username=? OR email=?) AND is_active=0').get(idVal, idVal);
  if (!user || !verifyPassword(String(password || ''), user.password_hash)) return res.status(401).json({ error: 'Invalid credentials' });
  db.prepare('UPDATE users SET is_active=1 WHERE id=?').run(user.id);
  res.json({ token: createToken(user.id, 'mobile'), user: publicUser(user, user.id) });
});
router.delete('/account', requireAuth, (req, res) => {
  db.prepare('DELETE FROM users WHERE id=?').run(req.userId);
  res.json({ ok: true, deleted: true });
});

export default router;
