import { Router } from 'express';
import { db, getSetting, setSetting, now } from '../db.js';
import { requireAuth } from '../auth.js';
import { publicUser } from '../auth.js';

const router = Router();

export const DEFAULT_SETTINGS = {
  theme: 'system', accent: 'violet', font_scale: 1, haptics: true,
  show_activity: true, hide_like_counts: false, who_can_dm: 'everyone',
  who_can_comment: 'everyone', allow_mentions: 'everyone', sensitive_content: 'blur',
  data_saver: false, autoplay: true, quiet_hours: false, push_likes: true,
  push_comments: true, push_follows: true, push_messages: true, keyword_filters: [],
  language: 'en', feed_mode: 'for_you', show_verified_badge: true,
  compact_cards: false, show_grid_lines: false, auto_capitalize: true,
  double_tap_like: true, story_auto_advance: true, reels_autoplay: true,
  translate_captions: false, alt_text_reminder: true, email_digest: 'weekly',
  activity_recommendations: true, suggested_accounts: true, personalized_ads: false,
  location_tagging: true, qr_private: false, blur_sensitive: true,
  high_contrast: false, reduce_motion: false, text_size: 'medium',
};

router.get('/', requireAuth, (req, res) => {
  const saved = Object.fromEntries(db.prepare('SELECT key,value FROM settings WHERE user_id=?').all(req.userId).map(r => [r.key, JSON.parse(r.value)]));
  res.json({ settings: { ...DEFAULT_SETTINGS, ...saved } });
});
router.patch('/', requireAuth, (req, res) => {
  const body = req.body || {};
  let count = 0;
  for (const [key, value] of Object.entries(body)) {
    if (typeof key === 'string' && key.length < 80 && ['object', 'boolean', 'number', 'string'].includes(typeof value)) {
      setSetting(req.userId, key, value);
      count++;
    }
  }
  db.prepare('UPDATE users SET private=? WHERE id=?').run(body.private_account ? 1 : 0, req.userId);
  if (body.status_text !== undefined) db.prepare('UPDATE users SET status_text=? WHERE id=?').run(String(body.status_text).slice(0, 100), req.userId);
  res.json({ updated: count, settings: { ...DEFAULT_SETTINGS, ...Object.fromEntries(db.prepare('SELECT key,value FROM settings WHERE user_id=?').all(req.userId).map(r => [r.key, JSON.parse(r.value)])) } });
});
router.get('/privacy', requireAuth, (req, res) => {
  res.json({ privacy: {
    private_account: !!req.user.private,
    who_can_dm: getSetting(req.userId, 'who_can_dm', 'everyone'),
    who_can_comment: getSetting(req.userId, 'who_can_comment', 'everyone'),
    allow_mentions: getSetting(req.userId, 'allow_mentions', 'everyone'),
    show_activity: getSetting(req.userId, 'show_activity', true),
    keyword_filters: getSetting(req.userId, 'keyword_filters', []),
    blocked: db.prepare('SELECT COUNT(*) c FROM blocks WHERE blocker_id=?').get(req.userId).c,
    restricted: db.prepare('SELECT COUNT(*) c FROM restrictions WHERE user_id=?').get(req.userId).c,
  } });
});
router.get('/export', requireAuth, (req, res) => {
  const user = publicUser(req.user, req.userId);
  const data = {
    exported_at: now(),
    profile: user,
    settings: Object.fromEntries(db.prepare('SELECT key,value FROM settings WHERE user_id=?').all(req.userId).map(r => [r.key, JSON.parse(r.value)])),
    posts: db.prepare('SELECT * FROM posts WHERE user_id=?').all(req.userId),
    stories: db.prepare('SELECT * FROM stories WHERE user_id=?').all(req.userId),
    comments: db.prepare('SELECT * FROM comments WHERE user_id=?').all(req.userId),
    collections: db.prepare('SELECT * FROM collections WHERE user_id=?').all(req.userId),
    saved_posts: db.prepare('SELECT * FROM saves WHERE user_id=?').all(req.userId),
    followers: db.prepare('SELECT followee_id,created_at FROM follows WHERE followee_id=?').all(req.userId),
    following: db.prepare('SELECT follower_id,created_at FROM follows WHERE follower_id=?').all(req.userId),
  };
  res.setHeader('Content-Disposition', 'attachment; filename="chitra-data-export.json"');
  res.json(data);
});
router.post('/language', requireAuth, (req, res) => {
  const language = String(req.body?.language || 'en').slice(0, 10);
  setSetting(req.userId, 'language', language);
  res.json({ language });
});

export default router;
