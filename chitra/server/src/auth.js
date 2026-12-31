import crypto from 'node:crypto';
import { db, uid, now, hashPassword, verifyPassword } from './db.js';

const SECRET = process.env.CHITRA_SECRET || 'chitra-local-dev-secret-change-in-production-2026';

function b64u(input) {
  return Buffer.from(input).toString('base64url');
}
function sign(payload) {
  return crypto.createHmac('sha256', SECRET).update(payload).digest('base64url');
}
export function createToken(userId, device = '') {
  const header = b64u(JSON.stringify({ alg: 'HS256', typ: 'JWT' }));
  const body = b64u(JSON.stringify({ sub: userId, iat: Date.now(), exp: Date.now() + 1000 * 60 * 60 * 24 * 90, jti: uid() }));
  const token = `${header}.${body}.${sign(`${header}.${body}`)}`;
  const tokenHash = crypto.createHash('sha256').update(token).digest('hex');
  db.prepare('INSERT INTO sessions (id,user_id,token_hash,device,created_at,expires_at) VALUES (?,?,?,?,?,?)')
    .run(uid('ses_'), userId, tokenHash, device, now(), new Date(Date.now() + 1000 * 60 * 60 * 24 * 90).toISOString());
  return token;
}
export function tokenUserId(token) {
  if (!token) return null;
  const parts = String(token).split('.');
  if (parts.length !== 3 || sign(`${parts[0]}.${parts[1]}`) !== parts[2]) return null;
  try {
    const payload = JSON.parse(Buffer.from(parts[1], 'base64url').toString());
    if (payload.exp < Date.now()) return null;
    const hash = crypto.createHash('sha256').update(token).digest('hex');
    const session = db.prepare('SELECT user_id FROM sessions WHERE token_hash = ?').get(hash);
    return session ? session.user_id : null;
  } catch { return null; }
}
export function revokeToken(token) {
  if (!token) return;
  const hash = crypto.createHash('sha256').update(token).digest('hex');
  db.prepare('DELETE FROM sessions WHERE token_hash = ?').run(hash);
}
export function getBearer(req) {
  const h = req.headers.authorization || '';
  return h.startsWith('Bearer ') ? h.slice(7).trim() : null;
}
export function optionalAuth(req, _res, next) {
  req.userId = tokenUserId(getBearer(req));
  next();
}
export function requireAuth(req, res, next) {
  req.userId = tokenUserId(getBearer(req));
  if (!req.userId) return res.status(401).json({ error: 'Authentication required' });
  const user = db.prepare('SELECT * FROM users WHERE id = ? AND is_active = 1').get(req.userId);
  if (!user) return res.status(401).json({ error: 'Account unavailable' });
  req.user = user;
  next();
}
export function publicUser(u, viewerId = null) {
  if (!u) return null;
  const following = viewerId ? !!db.prepare('SELECT 1 FROM follows WHERE follower_id=? AND followee_id=?').get(viewerId, u.id) : false;
  const follower = viewerId ? !!db.prepare('SELECT 1 FROM follows WHERE follower_id=? AND followee_id=?').get(u.id, viewerId) : false;
  const postsCount = db.prepare('SELECT COUNT(*) c FROM posts WHERE user_id=? AND is_draft=0 AND archived=0').get(u.id).c;
  const followersCount = db.prepare('SELECT COUNT(*) c FROM follows WHERE followee_id=?').get(u.id).c;
  const followingCount = db.prepare('SELECT COUNT(*) c FROM follows WHERE follower_id=?').get(u.id).c;
  return {
    id: u.id, username: u.username, name: u.name, bio: u.bio || '', website: u.website || '',
    location: u.location || '', pronouns: u.pronouns || '', category: u.category || '',
    avatar: u.avatar || '', cover: u.cover || '', verified: !!u.verified,
    private: !!u.private, badge: u.badge || '', status_text: u.status_text || '',
    link_in_bio: JSON.parse(u.link_in_bio || '[]'), streak: u.streak || 0,
    two_factor_enabled: !!u.two_factor_enabled, last_seen: u.last_seen || null,
    created_at: u.created_at,
    counts: { posts: postsCount, followers: followersCount, following: followingCount },
    following, follower,
  };
}
export { hashPassword, verifyPassword };
