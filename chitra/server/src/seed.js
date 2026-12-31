import { db, uid, now, hashPassword, extractHashtags, syncHashtags, jstring } from './db.js';

export function seedIfEmpty() {
  if (db.prepare('SELECT COUNT(*) c FROM users').get().c > 0) return false;
  const t = (minsAgo) => new Date(Date.now() - minsAgo * 60000).toISOString();
  const mkUser = ({ username, name, bio, email, location, verified, badge, avatarColor, website, category, streak, isPrivate }) => {
    const id = uid('usr_');
    db.prepare(`INSERT INTO users (id,username,name,email,password_hash,bio,website,location,category,avatar,cover,verified,private,badge,streak,last_seen,created_at)
                VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?)`)
      .run(id, username, name, email, hashPassword('chitra123'), bio, website || '', location || '', category || '',
        `https://api.dicebear.com/9.x/avataaars/svg?seed=${username}&backgroundColor=${avatarColor}`,
        '', verified ? 1 : 0, isPrivate ? 1 : 0, badge || '', streak || 0, t(2), t(60 * 24 * 90));
    db.prepare('INSERT INTO collections (id,user_id,name,emoji,is_private,created_at) VALUES (?,?,?,?,1,?)').run(uid('col_'), id, 'Favorites', '❤️', t(60 * 24 * 90));
    db.prepare('INSERT INTO collections (id,user_id,name,emoji,is_private,created_at) VALUES (?,?,?,?,1,?)').run(uid('col_'), id, 'Inspiration', '✨', t(60 * 24 * 90));
    return id;
  };

  const demo = mkUser({ username: 'demo', name: 'Aarav Sharma', email: 'demo@chitra.app', bio: 'Chasing light, chai & good stories ☕📷\nChandigarh, IN', location: 'Chandigarh, India', avatarColor: 'f3e8ff', badge: 'Early Bird', streak: 12, category: 'Photographer' });
  const mira = mkUser({ username: 'mira.frames', name: 'Mira Kapoor', email: 'mira@chitra.app', bio: 'Frames from the mountains & everywhere in between.', location: 'Manali, India', verified: true, badge: 'Creator', avatarColor: 'ffe4e6', category: 'Digital creator', streak: 31 });
  const kabir = mkUser({ username: 'kabir.eats', name: 'Kabir Malhotra', email: 'kabir@chitra.app', bio: 'Chai first, questions later 🫖', location: 'Delhi, India', verified: true, badge: 'Foodie', avatarColor: 'ffedd5', category: 'Food' });
  const ananya = mkUser({ username: 'ananya.styles', name: 'Ananya Verma', email: 'ananya@chitra.app', bio: 'Slow fashion • street stories • sunny days', location: 'Mumbai, India', badge: 'Trendsetter', avatarColor: 'e0e7ff', category: 'Fashion' });
  const dev = mkUser({ username: 'dev.ocean', name: 'Dev Mehta', email: 'dev@chitra.app', bio: 'Salt water & wide angles 🌊', location: 'Goa, India', verified: true, badge: 'Explorer', avatarColor: 'cffafe', category: 'Travel' });
  const meera = mkUser({ username: 'meera.rooms', name: 'Meera Nair', email: 'meera@chitra.app', bio: 'Spaces that feel like exhaling.', location: 'Bengaluru, India', avatarColor: 'dcfce7', category: 'Interior design' });
  const neo = mkUser({ username: 'neo.nights', name: 'Neo Bhatia', email: 'neo@chitra.app', bio: 'After dark, city turns into poetry ✨', location: 'Pune, India', badge: 'Night Owl', avatarColor: 'fae8ff', category: 'Photographer' });

  const userIds = [demo, mira, kabir, ananya, dev, meera, neo];
  for (const u of userIds) {
    if (u !== demo) db.prepare('INSERT INTO follows VALUES (?,?,0,?)').run(demo, u, t(60 * 24 * 20));
    if (u !== demo && u !== mira && u !== kabir) db.prepare('INSERT INTO follows VALUES (?,?,0,?)').run(u, demo, t(60 * 24 * 10));
  }
  db.prepare('UPDATE users SET link_in_bio=? WHERE id=?').run(jstring([{ title: 'My photo zine', url: 'https://example.com/zine' }, { title: 'Print shop', url: 'https://example.com/prints' }]), demo);

  const mkPost = ({ userId, type = 'image', media = [], caption, location = '', mood = '', sound = '', minsAgo, likes = [], poll, reel_meta, filter = '' }) => {
    const id = uid('pst_');
    const tags = extractHashtags(caption);
    db.prepare(`INSERT INTO posts (id,user_id,type,caption,media,location,mood,filter,sound,hashtags,poll,reel_meta,created_at)
                VALUES (?,?,?,?,?,?,?,?,?,?,?,?,?)`)
      .run(id, userId, type, caption, jstring(media), location, mood, filter, sound, jstring(tags), poll ? jstring(poll) : null, reel_meta ? jstring(reel_meta) : null, t(minsAgo));
    syncHashtags(tags);
    for (const liker of likes) db.prepare('INSERT OR IGNORE INTO post_likes VALUES (?,?,?)').run(id, liker, t(Math.max(1, minsAgo - 5)));
    return id;
  };

  const p1 = mkPost({ userId: mira, media: ['/uploads/seed_himalaya.jpg'], caption: 'First light over the Himalayas. Some mornings make the whole climb worth it. 🏔️✨ #travel #mountains #goldenhour', location: 'Manali, India', mood: 'dreamy', filter: 'warm', minsAgo: 35, likes: [demo, kabir, ananya, dev, meera, neo] });
  const p2 = mkPost({ userId: kabir, type: 'carousel', media: ['/uploads/seed_chai.jpg', '/uploads/seed_street.jpg'], caption: 'Chai, old friends, and a slow afternoon. Recipe in the comments ☕ #food #chai #slowliving', location: 'Chandigarh, India', mood: 'cozy', minsAgo: 110, likes: [demo, mira, ananya, neo] });
  const p3 = mkPost({ userId: ananya, media: ['/uploads/seed_street.jpg'], caption: 'Mustard season. Wore this to get groceries and ended up doing a whole photoshoot 😌 #fashion #streetstyle #ootd', location: 'Sector 17, Chandigarh', mood: 'bold', filter: 'film', minsAgo: 240, likes: [demo, mira, kabir, meera, dev] });
  const p4 = mkPost({ userId: dev, type: 'reel', media: ['/uploads/seed_ocean.jpg'], caption: 'POV: you finally made it to the coast 🌊 #travel #ocean #reels', location: 'Palolem, Goa', mood: 'chill', sound: 'Monsoon Drive', minsAgo: 380, likes: [demo, mira, kabir, ananya, neo, meera], reel_meta: { duration: 18, speed: 1, audio: 'Monsoon Drive' } });
  const p5 = mkPost({ userId: meera, media: ['/uploads/seed_studio.jpg'], caption: 'Sunday light hits different in a room with no clutter. #interior #design #minimal', location: 'Bengaluru, India', mood: 'chill', minsAgo: 620, likes: [demo, mira, ananya] });
  const p6 = mkPost({ userId: neo, media: ['/uploads/seed_night.jpg'], caption: 'The city after rain belongs to nobody and everyone. #nightphotography #citylights #mood', location: 'Pune, India', mood: 'moody', filter: 'neon', minsAgo: 900, likes: [demo, mira, kabir, dev] });
  const p7 = mkPost({ userId: demo, media: ['/uploads/seed_chai.jpg'], caption: 'Testing out the new Chitra app with my favorite subject: cutting chai. ☕ #chitra #chai #firstpost', location: 'Chandigarh, India', mood: 'grateful', minsAgo: 1440, likes: [mira, kabir, ananya, dev, meera, neo] });
  const p8 = mkPost({ userId: mira, type: 'poll', caption: 'Where should the next spring escape be? 🌿 #travel #poll', minsAgo: 1800, poll: { question: 'Next escape?', options: [{ text: 'Himachal mountains', votes: 24 }, { text: 'Goa beaches', votes: 17 }, { text: 'Rajasthan dunes', votes: 11 }], voters: [] } });

  const mkComment = (postId, userId, text, minsAgo, parentId = null) => {
    const id = uid('cmt_');
    db.prepare('INSERT INTO comments (id,post_id,user_id,parent_id,text,created_at) VALUES (?,?,?,?,?,?)')
      .run(id, postId, userId, parentId, text, t(minsAgo));
    return id;
  };
  const c1 = mkComment(p1, demo, 'That light is unreal 😍 Which viewpoint was this?', 25);
  mkComment(p1, mira, 'Just above the old ropeway, right before the clouds rolled in!', 20, c1);
  mkComment(p1, kabir, 'Adding this to my list immediately 🏔️', 18);
  mkComment(p2, ananya, 'Need that chai recipe please!', 90);
  mkComment(p3, demo, 'The color with this lighting 🔥', 200);
  mkComment(p4, neo, 'That transition at 0:08 is so smooth', 300);
  mkComment(p7, mira, 'Chitra looks so clean! Welcome aboard ✨', 1300);

  for (const [postId, userId] of [[p1, demo], [p2, demo], [p1, kabir], [p3, demo]]) {
    db.prepare('INSERT OR IGNORE INTO saves VALUES (?,?,NULL,?)').run(userId, postId, t(15));
  }

  // Stories
  const stories = [
    { userId: mira, media: '/uploads/seed_himalaya.jpg', caption: 'Sunrise hike 🥾', minsAgo: 45, stickers: [{ type: 'poll', question: 'Moonsoon or winter?', options: [{ text: 'Monsoon', votes: 8 }, { text: 'Winter', votes: 14 }] }] },
    { userId: kabir, media: '/uploads/seed_chai.jpg', caption: 'Afternoon fuel ☕', minsAgo: 70, stickers: [{ type: 'emoji', emoji: '☕', votes: 12 }] },
    { userId: ananya, media: '/uploads/seed_street.jpg', caption: 'OOTD check 👗', minsAgo: 120, stickers: [] },
    { userId: dev, media: '/uploads/seed_ocean.jpg', caption: 'Wish you were here 🌊', minsAgo: 160, stickers: [{ type: 'quiz', question: 'Guess the beach?', options: [{ text: 'Palolem', votes: 9 }, { text: 'Varkala', votes: 4 }] }] },
    { userId: meera, media: '/uploads/seed_studio.jpg', caption: 'Slow Sunday', minsAgo: 210, stickers: [] },
    { userId: neo, media: '/uploads/seed_night.jpg', caption: '12:34 AM', minsAgo: 300, stickers: [] },
    { userId: demo, media: '/uploads/seed_himalaya.jpg', caption: 'Dreaming of a getaway ✨', minsAgo: 500, stickers: [] },
  ];
  for (const s of stories) {
    const id = uid('sty_');
    const created = t(s.minsAgo);
    db.prepare('INSERT INTO stories (id,user_id,media,media_type,caption,background,stickers,close_friends_only,views_count,archived,created_at,expires_at) VALUES (?,?,?,?,?,?,?,?,0,0,?,?)')
      .run(id, s.userId, s.media, 'image', s.caption, '#7C3AED', jstring(s.stickers), 0, created, new Date(Date.now() + 20 * 3600000).toISOString());
    for (const viewer of userIds) {
      if (viewer === s.userId || Math.random() > 0.6) continue;
      db.prepare('INSERT OR IGNORE INTO story_views VALUES (?,?,NULL,?)').run(id, viewer, t(Math.max(1, s.minsAgo - 5)));
    }
    db.prepare('UPDATE stories SET views_count=? WHERE id=?').run(db.prepare('SELECT COUNT(*) c FROM story_views WHERE story_id=?').get(id).c, id);
  }
  db.prepare('INSERT INTO highlights VALUES (?,?,?,?,?,?)').run(uid('hl_'), mira, 'Mountains', '/uploads/seed_himalaya.jpg', '[]', t(1000));
  db.prepare('INSERT INTO highlights VALUES (?,?,?,?,?,?)').run(uid('hl_'), kabir, 'Chai Diaries', '/uploads/seed_chai.jpg', '[]', t(1000));

  // Messages
  const conv = uid('cnv_');
  db.prepare('INSERT INTO conversations VALUES (?,?,?,?,?,?,?)').run(conv, 'direct', '', '', demo, 0, t(300));
  db.prepare('INSERT INTO conversation_members VALUES (?,?,"member",0,0,0,NULL,?)').run(conv, demo, t(300));
  db.prepare('INSERT INTO conversation_members VALUES (?,?,"member",0,0,0,NULL,?)').run(conv, mira, t(300));
  const msgs = [
    [mira, 'Hey Aarav! Loved your first post on Chitra ✨', 280],
    [demo, 'Thank you Mira! Your Himalaya shot is still stuck in my head 🏔️', 270],
    [mira, 'Haha thank you! We should plan a shoot in Manali sometime', 260],
    [demo, 'Done. Chai is on me ☕', 250],
    [mira, 'Deal 🤝', 245],
  ];
  for (const [sender, body, minsAgo] of msgs) {
    db.prepare('INSERT INTO messages VALUES (?,?,?,?,?,?,?,?,0,?)').run(uid('msg_'), conv, sender, 'text', body, '', null, '{}', t(minsAgo));
  }
  const group = uid('cnv_');
  db.prepare('INSERT INTO conversations VALUES (?,?,?,?,?,?,?)').run(group, 'group', 'Chandigarh Creators 📸', '', demo, 0, t(500));
  for (const u of [demo, kabir, ananya, neo]) db.prepare('INSERT INTO conversation_members VALUES (?,?,"member",0,0,0,NULL,?)').run(group, u, t(500));
  db.prepare('INSERT INTO messages VALUES (?,?,?,?,?,?,?,?,0,?)').run(uid('msg_'), group, kabir, 'text', 'Anyone up for a golden hour walk at Sector 17 this weekend?', 120, null, '{}', t(120));

  // Notifications
  const notifications = [
    [demo, mira, 'like', p7, 'liked your post'],
    [demo, kabir, 'comment', p7, 'commented on your post'],
    [demo, ananya, 'follow', ananya, 'started following you'],
    [demo, dev, 'story_view', null, 'viewed your story'],
    [demo, mira, 'message', conv, 'sent you a message'],
    [demo, neo, 'mention', p6, 'mentioned you in a comment'],
  ];
  for (const [to, actor, type, entity, text] of notifications) {
    db.prepare('INSERT INTO notifications VALUES (?,?,?,?,?,?,0,?)').run(uid('ntf_'), to, actor, type, entity || '', text, t(20 + Math.floor(Math.random() * 200)));
  }

  // Circles, challenges, broadcasts
  const circle = uid('cir_');
  db.prepare('INSERT INTO circles VALUES (?,?,?,?,?,?,?,?)').run(circle, 'Chandigarh Film Club', 'Weekly photo walks, critiques and chai.', '🎞️', demo, jstring(['Be kind', 'Share original work', 'No spam']), 0, t(2000));
  for (const u of userIds) db.prepare('INSERT INTO circle_members VALUES (?,?,?,?)').run(circle, u, u === demo ? 'owner' : 'member', t(1000));
  db.prepare('INSERT INTO challenges VALUES (?,?,?,?,?,?,?,?,?)').run(uid('chl_'), '7 Days of Golden Hour', 'Post one golden-hour frame every day for a week.', '🌅', 'goldenhour', t(400), new Date(Date.now() + 7 * 86400000).toISOString(), mira, t(500));
  db.prepare('INSERT INTO challenges VALUES (?,?,?,?,?,?,?,?,?)').run(uid('chl_'), 'Chai Chronicles', 'Show us your favorite chai moment.', '☕', 'chai', t(1000), new Date(Date.now() + 10 * 86400000).toISOString(), kabir, t(1000));
  const brc = uid('brc_');
  db.prepare('INSERT INTO broadcasts VALUES (?,?,?,?,?,?)').run(brc, mira, 'Mira’s Field Notes', 'Weekly gear tips & mountain stories', '📣', t(2000));
  db.prepare('INSERT INTO broadcast_posts VALUES (?,?,?,"{}",?)').run(uid('brp_'), brc, 'New lens test in Manali this weekend — full writeup soon! 🏔️', t(90));

  // Demo settings
  for (const key of ['theme', 'accent', 'font_scale', 'haptics', 'show_activity', 'hide_like_counts', 'who_can_dm', 'who_can_comment', 'allow_mentions', 'sensitive_content', 'data_saver', 'autoplay', 'push_likes', 'push_comments', 'push_follows', 'push_messages', 'keyword_filters', 'language', 'feed_mode']) {
    db.prepare('INSERT OR IGNORE INTO settings VALUES (?,?,?)').run(demo, key, JSON.stringify(
      { theme: 'system', accent: 'violet', font_scale: 1, haptics: true, show_activity: true, hide_like_counts: false,
        who_can_dm: 'everyone', who_can_comment: 'everyone', allow_mentions: 'everyone', sensitive_content: 'blur',
        data_saver: false, autoplay: true, push_likes: true, push_comments: true, push_follows: true, push_messages: true,
        keyword_filters: [], language: 'en', feed_mode: 'for_you' }[key]));
  }
  return true;
}
