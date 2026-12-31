import { Router } from 'express';
import { db, now } from '../db.js';
import { optionalAuth, requireAuth } from '../auth.js';
import { hydratePost, visiblePostIds } from '../helpers.js';

const router = Router();

// Built-in + community audio tracks
const BUILTIN_TRACKS = [
  { id: 'trk_1', title: 'City Lights (Lo-Fi)', artist: 'Chitra Audio', duration: 32, cover: '', plays: 12840 },
  { id: 'trk_2', title: 'Monsoon Drive', artist: 'Aarav Beats', duration: 28, cover: '', plays: 9421 },
  { id: 'trk_3', title: 'Golden Hour', artist: 'Mira Waves', duration: 24, cover: '', plays: 7812 },
  { id: 'trk_4', title: 'Midnight Chai', artist: 'Sarvam Sound', duration: 30, cover: '', plays: 6530 },
  { id: 'trk_5', title: 'Original Audio', artist: 'Chitra', duration: 15, cover: '', plays: 0 },
];

router.get('/tracks', (_req, res) => {
  const custom = db.prepare("SELECT sound AS title, user_id AS artist_id, COUNT(*) plays FROM posts WHERE type='reel' AND sound!='' GROUP BY sound ORDER BY plays DESC LIMIT 20").all();
  res.json({ tracks: BUILTIN_TRACKS, trending: custom });
});
router.get('/feed', optionalAuth, (req, res) => {
  const { limit, offset } = paginateSafe(req);
  const { blocked } = visiblePostIds(req.userId);
  const blockedSql = blocked.size ? ` AND user_id NOT IN (${[...blocked].map(() => '?').join(',')})` : '';
  const rows = db.prepare(`SELECT * FROM posts WHERE type='reel' AND is_draft=0 AND archived=0 AND scheduled_at IS NULL${blockedSql} ORDER BY created_at DESC LIMIT ? OFFSET ?`)
    .all(...blocked, limit, offset);
  res.json({ reels: rows.map(r => hydratePost(r, req.userId)) });
});
router.get('/:id/remix-info', optionalAuth, (req, res) => {
  const row = db.prepare("SELECT * FROM posts WHERE id=? AND type='reel'").get(req.params.id);
  if (!row) return res.status(404).json({ error: 'Reel not found' });
  res.json({ allow_remix: !!row.allow_remix, sound: row.sound, reel_meta: JSON.parse(row.reel_meta || '{}'), original: hydratePost(row, req.userId) });
});
router.post('/:id/remix', requireAuth, (req, res) => {
  const row = db.prepare("SELECT * FROM posts WHERE id=? AND type='reel'").get(req.params.id);
  if (!row || !row.allow_remix) return res.status(403).json({ error: 'Remix disabled' });
  res.json({ remix_of: row.id, sound: row.sound, suggested_stickers: ['🎬 Remix', '@' + db.prepare('SELECT username FROM users WHERE id=?').get(row.user_id)?.username] });
});

function paginateSafe(req) {
  return { limit: Math.min(30, Math.max(1, Number(req.query.limit) || 10)), offset: Math.max(0, Number(req.query.offset) || 0) };
}
export default router;
