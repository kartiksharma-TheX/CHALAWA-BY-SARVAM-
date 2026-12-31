#!/usr/bin/env node
// Comprehensive API test suite for Chitra backend.
// Usage: node scripts/test-api.mjs [baseUrl]
const BASE = process.argv[2] || 'http://127.0.0.1:4000';
let passed = 0, failed = 0;
const failures = [];

async function req(method, path, { token, body, expect } = {}) {
  const headers = {};
  if (token) headers.Authorization = `Bearer ${token}`;
  if (body !== undefined) headers['Content-Type'] = 'application/json';
  const res = await fetch(BASE + path, { method, headers, body: body !== undefined ? JSON.stringify(body) : undefined });
  let data = null;
  try { data = await res.json(); } catch {}
  const ok = expect ? expect(res.status, data) : res.status >= 200 && res.status < 300;
  if (ok) passed++;
  else { failed++; failures.push(`${method} ${path} -> ${res.status} ${JSON.stringify(data)?.slice(0, 180)}`); }
  return { status: res.status, data };
}
const ok2 = (s) => s >= 200 && s < 300;

async function main() {
  console.log(`Testing Chitra API at ${BASE} ...`);
  const health = await req('GET', '/api/health');
  if (health.status !== 200) { console.error('Server unreachable'); process.exit(1); }

  const suffix = Math.random().toString(36).slice(2, 8);
  const reg = await req('POST', '/api/auth/register', { body: { username: `test_${suffix}`, name: 'Test User', email: `t_${suffix}@chitra.app`, password: 'secret123' } });
  let token = reg.data?.token;
  const me = await req('GET', '/api/auth/me', { token });
  const myId = me.data?.user?.id;
  const login = await req('POST', '/api/auth/login', { body: { identifier: 'demo', password: 'chitra123' } });
  const demo = login.data?.token;
  const demoId = login.data?.user?.id;
  const demoProfile = (await req('GET', '/api/users/demo', { token: demo })).data;
  const otherId = demoProfile.id;

  // Auth & account
  await req('POST', '/api/auth/login', { body: { identifier: 'demo', password: 'wrong' }, expect: (s) => s === 401 });
  await req('POST', '/api/auth/2fa/setup', { token });
  await req('POST', '/api/auth/2fa/disable', { token });
  await req('GET', '/api/auth/sessions', { token });
  await req('GET', '/api/auth/login-alerts', { token });
  await req('PATCH', '/api/auth/me', { token, body: { bio: 'Testing Chitra', location: 'Chandigarh', website: 'https://example.com', pronouns: 'he/him', category: 'Tech', status_text: 'Building ✨' } });
  await req('PATCH', '/api/auth/username', { token, body: { username: `new_${suffix}` } });
  await req('POST', '/api/auth/password', { token, body: { current_password: 'secret123', new_password: 'secret456' } });
  await req('POST', '/api/auth/logout-all', { token });
  const relogin = await req('POST', '/api/auth/login', { body: { identifier: `new_${suffix}`, password: 'secret456' } });
  token = relogin.data?.token;

  // Users & social graph
  await req('GET', '/api/users/demo', { token });
  await req('GET', `/api/users/${otherId}/followers`, { token });
  await req('GET', `/api/users/${otherId}/following`, { token });
  await req('GET', `/api/users/${otherId}/mutuals`, { token });
  await req('POST', `/api/users/${otherId}/follow`, { token });
  await req('POST', `/api/users/${otherId}/close-friend`, { token, body: { close_friend: true } });
  await req('GET', '/api/users/me/close-friends', { token });
  await req('GET', '/api/users/me/follow-requests', { token });
  await req('POST', `/api/users/${otherId}/mute`, { token });
  await req('GET', '/api/users/me/muted', { token });
  await req('POST', `/api/users/${otherId}/mute`, { token });
  await req('POST', `/api/users/${otherId}/restrict`, { token });
  await req('POST', `/api/users/${otherId}/restrict`, { token });
  await req('POST', `/api/users/${otherId}/report`, { token, body: { reason: 'spam' } });
  await req('POST', `/api/users/${otherId}/block`, { token });
  await req('GET', '/api/users/me/blocked', { token });
  await req('DELETE', `/api/users/${otherId}/block`, { token });
  await req('POST', '/api/users/me/presence', { token, body: { online: true } });
  await req('POST', '/api/users/me/badge', { token, body: { badge: 'Explorer' } });
  await req('GET', '/api/users/me/follow-requests', { token: demo });

  // Posts & feed
  const p = await req('POST', '/api/posts', { token, body: { type: 'text', caption: 'Hello Chitra #test #chitra', mood: 'happy', location: 'Chandigarh', alt_text: 'A greeting' } });
  const postId = p.data?.post?.id;
  await req('GET', '/api/posts?mode=for_you', { token });
  await req('GET', '/api/posts?mode=recent', { token });
  await req('GET', '/api/posts?mode=following', { token });
  await req('GET', '/api/posts?mode=reels', { token });
  await req('GET', '/api/posts?mode=hashtag&tag=chitra', { token });
  await req('GET', '/api/posts?mode=mood&mood=happy', { token });
  await req('GET', '/api/posts?mode=location&location=Chandigarh', { token });
  await req('GET', `/api/posts?mode=user&user_id=${myId}`, { token });
  await req('GET', `/api/posts/${postId}`, { token });
  await req('PATCH', `/api/posts/${postId}`, { token, body: { caption: 'Updated hello #chitra', pinned: true } });
  await req('POST', `/api/posts/${postId}/like`, { token });
  await req('GET', `/api/posts/${postId}/likes`, { token });
  await req('POST', `/api/posts/${postId}/like`, { token });
  await req('POST', `/api/posts/${postId}/save`, { token });
  await req('GET', '/api/posts?mode=saved', { token });
  await req('POST', `/api/posts/${postId}/share`, { token });
  await req('POST', `/api/posts/${postId}/report`, { token, body: { reason: 'other' } });
  await req('POST', `/api/posts/${postId}/hide`, { token });
  await req('POST', `/api/posts/${postId}/not-interested`, { token });
  const poll = await req('POST', '/api/posts', { token, body: { type: 'poll', caption: 'Pick one', poll: { options: ['A', 'B'] } } });
  await req('POST', `/api/posts/${poll.data?.post?.id}/poll/vote`, { token, body: { option: 1 } });
  const reel = await req('POST', '/api/posts', { token, body: { type: 'reel', caption: 'My reel #reels', allow_empty: true, sound: 'Golden Hour', reel_meta: { duration: 12 } } });
  await req('GET', '/api/reels/feed', { token });
  await req('GET', '/api/reels/tracks', { token });
  await req('GET', `/api/reels/${reel.data?.post?.id}/remix-info`, { token });
  await req('POST', `/api/reels/${reel.data?.post?.id}/remix`, { token });
  await req('GET', '/api/posts/hashtags/trending', { token });
  await req('GET', '/api/posts?mode=drafts', { token });
  await req('GET', '/api/posts?mode=scheduled', { token });
  await req('GET', '/api/posts?mode=archive', { token });

  // Collections
  const col = await req('POST', '/api/posts/me/collections', { token, body: { name: 'Weekend', emoji: '🌴' } });
  const colId = col.data?.collection?.id;
  await req('GET', '/api/posts/me/collections', { token });
  await req('POST', `/api/posts/${postId}/save`, { token, body: { collection_id: colId } });
  await req('GET', `/api/posts?mode=saved&collection_id=${colId}`, { token });
  await req('PATCH', `/api/posts/me/collections/${colId}`, { token, body: { name: 'Trips' } });
  await req('DELETE', `/api/posts/me/collections/${colId}`, { token });

  // Comments
  const c = await req('POST', `/api/comments/post/${postId}`, { token, body: { text: 'First comment! @demo' } });
  const commentId = c.data?.comment_id;
  await req('GET', `/api/comments/post/${postId}`, { token });
  await req('POST', `/api/comments/post/${postId}`, { token, body: { text: 'A reply', parent_id: commentId } });
  await req('POST', `/api/comments/${commentId}/like`, { token });
  await req('PATCH', `/api/comments/${commentId}`, { token, body: { text: 'Edited comment @demo' } });
  await req('POST', `/api/comments/${commentId}/pin`, { token });
  await req('POST', `/api/comments/${commentId}/hide`, { token });
  await req('DELETE', `/api/comments/${commentId}`, { token });
  await req('GET', '/api/comments/me/mentions', { token });

  // Stories & highlights
  const st = await req('POST', '/api/stories', { token, body: { caption: 'My story', background: '#EC4899', stickers: [{ type: 'poll', question: 'Cool?', options: [{ text: 'Yes', votes: 0 }, { text: 'No', votes: 0 }] }] } });
  const storyId = st.data?.story?.id;
  await req('GET', '/api/stories/feed', { token });
  await req('GET', '/api/stories/me', { token });
  await req('GET', '/api/stories/archive', { token });
  await req('POST', `/api/users/${myId}/follow`, { token: demo });
  await req('POST', `/api/stories/${storyId}/view`, { token: demo, body: { reply_text: 'Nice!' } });
  await req('POST', `/api/stories/${storyId}/sticker/0/vote`, { token: demo, body: { option: 0 } });
  await req('PATCH', `/api/stories/${storyId}`, { token, body: { caption: 'Updated story' } });
  const hl = await req('POST', '/api/stories/highlights', { token, body: { title: 'Best', story_ids: [storyId] } });
  await req('GET', `/api/stories/highlights/${myId}`, { token });
  await req('PATCH', `/api/stories/highlights/${hl.data?.highlight?.id}`, { token, body: { title: 'Favorites' } });
  await req('DELETE', `/api/stories/highlights/${hl.data?.highlight?.id}`, { token });
  await req('DELETE', `/api/stories/${storyId}`, { token });

  // Messages
  const conv = await req('POST', '/api/messages/conversations', { token, body: { user_id: otherId } });
  const convId = conv.data?.conversation?.id;
  await req('GET', '/api/messages/conversations', { token });
  await req('GET', `/api/messages/conversations/${convId}`, { token });
  const msg = await req('POST', `/api/messages/conversations/${convId}/messages`, { token, body: { body: 'Hey demo!' } });
  const msgId = msg.data?.message?.id;
  await req('GET', `/api/messages/conversations/${convId}/messages`, { token });
  await req('POST', `/api/messages/${msgId}/react`, { token: demo, body: { emoji: '🔥' } });
  await req('POST', '/api/messages/typing', { token, body: { conversation_id: convId } });
  await req('PATCH', `/api/messages/conversations/${convId}`, { token, body: { pinned: true, muted: false, disappearing_seconds: 3600 } });
  await req('POST', `/api/messages/conversations/${convId}/members`, { token, body: { user_id: demoId } });
  await req('GET', '/api/messages/requests', { token });
  await req('GET', '/api/messages/search?q=Hey', { token });
  await req('DELETE', `/api/messages/${msgId}`, { token });
  const grp = await req('POST', '/api/messages/conversations', { token, body: { type: 'group', title: 'Test Group', user_ids: [otherId] } });
  await req('GET', `/api/messages/conversations/${grp.data?.conversation?.id}`, { token });
  await req('DELETE', `/api/messages/conversations/${grp.data?.conversation?.id}`, { token });

  // Notifications
  await req('GET', '/api/notifications', { token });
  await req('GET', '/api/notifications?type=like', { token });
  await req('POST', '/api/notifications/read', { token });
  await req('GET', '/api/notifications/settings', { token });
  await req('PATCH', '/api/notifications/settings', { token, body: { push_likes: false, quiet_hours: true } });
  await req('DELETE', '/api/notifications', { token });

  // Explore
  await req('GET', '/api/explore', { token });
  await req('GET', '/api/explore/search?q=chai', { token });
  await req('GET', '/api/explore/recent-searches', { token });
  await req('DELETE', '/api/explore/recent-searches', { token });
  await req('GET', '/api/explore/suggested', { token });
  await req('GET', '/api/explore/trending', { token });
  await req('GET', '/api/explore/topic/travel', { token });

  // Insights, settings, extras
  await req('GET', '/api/insights/overview', { token });
  await req('GET', '/api/insights/audience', { token });
  await req('GET', '/api/insights/content', { token });
  await req('GET', '/api/insights/drafts', { token });
  await req('POST', '/api/insights/schedule', { token, body: { post_id: postId, scheduled_at: new Date(Date.now() + 86400000).toISOString() } });
  await req('GET', '/api/settings', { token });
  await req('PATCH', '/api/settings', { token, body: { theme: 'dark', accent: 'sunset', haptics: false, keyword_filters: ['spam'] } });
  await req('GET', '/api/settings/privacy', { token });
  await req('GET', '/api/settings/export', { token });
  await req('POST', '/api/settings/language', { token, body: { language: 'hi' } });

  await req('GET', '/api/circles', { token });
  const cir = await req('POST', '/api/circles', { token, body: { name: 'Test Circle', description: 'Fun', emoji: '🎉' } });
  await req('POST', `/api/circles/${cir.data?.circle?.id}/join`, { token });
  await req('GET', `/api/circles/${cir.data?.circle?.id}/members`, { token });
  await req('DELETE', `/api/circles/${cir.data?.circle?.id}`, { token });
  await req('GET', '/api/challenges', { token });
  const chl = await req('POST', '/api/challenges', { token, body: { title: 'Test Challenge', hashtag: 'testday', days: 3 } });
  await req('POST', `/api/challenges/${chl.data?.challenge?.id}/join`, { token });
  await req('GET', '/api/events', { token });
  await req('GET', '/api/map', { token });
  await req('GET', '/api/broadcasts', { token });
  const brc = await req('POST', '/api/broadcasts', { token, body: { name: 'Test Channel' } });
  await req('POST', `/api/broadcasts/${brc.data?.broadcast?.id}/follow`, { token });
  const bp = await req('POST', `/api/broadcasts/${brc.data?.broadcast?.id}/posts`, { token, body: { text: 'Hello channel!' } });
  await req('POST', `/api/broadcasts/${brc.data?.broadcast?.id}/posts/${bp.data?.post?.id}/react`, { token, body: { emoji: '❤️' } });
  await req('GET', '/api/qr/demo', { token });
  await req('POST', '/api/qr/redeem', { token, body: { username: 'demo' } });
  await req('GET', '/api/referral', { token });
  await req('GET', '/api/link-in-bio/demo', { token });
  await req('POST', '/api/status', { token, body: { status_text: 'Online ✨', expires_hours: 3 } });
  await req('GET', '/api/moods', { token });
  await req('GET', '/api/feature-catalog', { token });
  await req('GET', '/api/health', { token });

  await req('DELETE', `/api/posts/${postId}`, { token });
  await req('DELETE', `/api/posts/${reel.data?.post?.id}`, { token });
  await req('DELETE', `/api/posts/${poll.data?.post?.id}`, { token });
  await req('POST', '/api/auth/logout', { token });
  await req('DELETE', '/api/auth/account', { token: (await req('POST', '/api/auth/register', { body: { username: `del_${suffix}`, name: 'Delete Me', password: 'secret123' } })).data?.token });

  console.log(`\nResult: ${passed} passed, ${failed} failed`);
  if (failed) { console.error('\nFailures:\n' + failures.join('\n')); process.exit(1); }
}

main().catch(e => { console.error(e); process.exit(1); });
