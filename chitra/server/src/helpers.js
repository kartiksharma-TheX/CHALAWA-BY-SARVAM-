import { db, jparse, now, isBlocked } from './db.js';
import { publicUser } from './auth.js';

export function hydratePost(row, viewerId = null, { includeComments = false } = {}) {
  if (!row) return null;
  const author = db.prepare('SELECT * FROM users WHERE id = ?').get(row.user_id);
  const likeCount = db.prepare('SELECT COUNT(*) c FROM post_likes WHERE post_id = ?').get(row.id).c;
  const commentCount = db.prepare('SELECT COUNT(*) c FROM comments WHERE post_id = ? AND hidden=0').get(row.id).c;
  const liked = viewerId ? !!db.prepare('SELECT 1 FROM post_likes WHERE post_id=? AND user_id=?').get(row.id, viewerId) : false;
  const saved = viewerId ? !!db.prepare('SELECT 1 FROM saves WHERE post_id=? AND user_id=?').get(row.id, viewerId) : false;
  const hideLikes = row.hide_likes || (viewerId && viewerId !== row.user_id && Number(db.prepare("SELECT value FROM settings WHERE user_id=? AND key='hide_like_counts'").get(row.user_id)?.value || 0));
  const post = {
    id: row.id,
    user: publicUser(author, viewerId),
    type: row.type,
    caption: row.caption,
    media: jparse(row.media, []),
    location: row.location,
    alt_text: row.alt_text,
    mood: row.mood,
    filter: row.filter,
    sound: row.sound,
    hashtags: jparse(row.hashtags, []),
    tagged_users: (jparse(row.tagged_users, []) || []).map(id => publicUser(db.prepare('SELECT * FROM users WHERE id=?').get(id), viewerId)).filter(Boolean),
    collab_with: (jparse(row.collab_with, []) || []).map(id => publicUser(db.prepare('SELECT * FROM users WHERE id=?').get(id), viewerId)).filter(Boolean),
    poll: jparse(row.poll),
    reel_meta: jparse(row.reel_meta),
    who_can_comment: row.who_can_comment,
    comments_disabled: !!row.comments_disabled,
    branded_content: !!row.branded_content,
    allow_remix: !!row.allow_remix,
    is_draft: !!row.is_draft,
    scheduled_at: row.scheduled_at,
    archived: !!row.archived,
    pinned: !!row.pinned,
    hide_likes: !!hideLikes,
    like_count: hideLikes ? null : likeCount,
    comment_count: commentCount,
    share_count: row.share_count || 0,
    liked, saved,
    created_at: row.created_at,
  };
  if (includeComments) {
    post.comments = listComments(row.id, viewerId);
  }
  return post;
}

export function listComments(postId, viewerId = null) {
  const rows = db.prepare('SELECT * FROM comments WHERE post_id=? AND hidden=0 ORDER BY pinned DESC, created_at ASC').all(postId);
  return rows.map(c => {
    const author = db.prepare('SELECT * FROM users WHERE id=?').get(c.user_id);
    return {
      id: c.id,
      user: publicUser(author, viewerId),
      text: c.text,
      parent_id: c.parent_id,
      pinned: !!c.pinned,
      like_count: db.prepare('SELECT COUNT(*) c FROM comment_likes WHERE comment_id=?').get(c.id).c,
      liked: viewerId ? !!db.prepare('SELECT 1 FROM comment_likes WHERE comment_id=? AND user_id=?').get(c.id, viewerId) : false,
      created_at: c.created_at,
    };
  });
}

export function visiblePostIds(viewerId) {
  const blocked = new Set();
  if (viewerId) {
    for (const r of db.prepare('SELECT blocker_id, blocked_id FROM blocks WHERE blocker_id=? OR blocked_id=?').all(viewerId, viewerId)) {
      blocked.add(r.blocker_id === viewerId ? r.blocked_id : r.blocker_id);
    }
  }
  const followed = viewerId ? new Set(db.prepare('SELECT followee_id FROM follows WHERE follower_id=?').all(viewerId).map(r => r.followee_id)) : new Set();
  return { blocked, followed };
}

export function paginate(req, defaultLimit = 20, maxLimit = 50) {
  const limit = Math.min(maxLimit, Math.max(1, Number(req.query.limit) || defaultLimit));
  const offset = Math.max(0, Number(req.query.offset) || 0);
  return { limit, offset };
}

export function recordActivity(userId, action, target = '') {
  db.prepare('INSERT INTO activity (id,user_id,action,target,created_at) VALUES (?,?,?,?,?)').run(`act_${Math.random().toString(36).slice(2)}`, userId, action, target, now());
}

export function notBlocked(viewerId, otherId) {
  return !viewerId || !isBlocked(viewerId, otherId);
}
