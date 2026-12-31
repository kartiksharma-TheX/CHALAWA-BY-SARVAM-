import React, { useState } from 'react';
import {
  Dimensions, Image, Modal, Pressable, ScrollView, Share, StyleSheet, Text, TextInput, View,
} from 'react-native';
import {
  Bookmark, Heart, MessageCircle, MoreHorizontal, Send, MapPin, Smile, Pin, Trash2,
  Flag, EyeOff, Copy, Archive, X, ChevronLeft, ChevronRight, BarChart3, Sparkles,
} from 'lucide-react-native';
import { api, mediaUrl, timeAgo } from '../api';
import { useApp } from '../store';
import { useAppTheme } from '../theme';
import { Avatar, Btn, VerifiedBadge } from './ui';
import type { Post } from '../types';

const W = Dimensions.get('window').width;

export function PostCard({ post, onChanged, onOpenProfile, onOpenChat, onOpenPost, onOpenComments, hideActions }: {
  post: Post;
  onChanged?: (post: Post) => void;
  onOpenProfile?: (userId: string) => void;
  onOpenChat?: (userId: string) => void;
  onOpenPost?: (post: Post) => void;
  onOpenComments?: (post: Post) => void;
  hideActions?: boolean;
}) {
  const t = useAppTheme();
  const { user: me, showToast, haptic, refreshAll } = useApp();
  const [p, setP] = useState<Post>(post);
  const [mediaIndex, setMediaIndex] = useState(0);
  const [comments, setComments] = useState<Post['comments']>(post.comments || []);
  const [showComments, setShowComments] = useState(false);
  const [showMenu, setShowMenu] = useState(false);
  const [showCollections, setShowCollections] = useState(false);
  const [collections, setCollections] = useState<any[]>([]);
  const [text, setText] = useState('');
  const [replyTo, setReplyTo] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const sync = (next: Post) => { setP(next); onChanged?.(next); };

  const toggleLike = async () => {
    haptic();
    try {
      const r = await api<{ liked: boolean; like_count: number }>(`/api/posts/${p.id}/like`, { method: 'POST' });
      sync({ ...p, liked: r.liked, like_count: p.like_count === null ? null : r.like_count });
    } catch (e: any) { showToast(e.message); }
  };
  const toggleSave = async (collectionId?: string) => {
    haptic();
    try {
      const r = await api<{ saved: boolean }>(`/api/posts/${p.id}/save`, { method: 'POST', body: collectionId ? { collection_id: collectionId } : {} });
      sync({ ...p, saved: r.saved });
      setShowCollections(false);
      showToast(r.saved ? 'Saved to collection 🔖' : 'Removed from saved');
    } catch (e: any) { showToast(e.message); }
  };
  const openCollections = async () => {
    if (!p.saved) return toggleSave();
    try { const r = await api('/api/posts/me/collections'); setCollections(r.collections); } catch {}
    setShowCollections(true);
  };
  const postComment = async () => {
    if (!text.trim() || busy) return;
    setBusy(true);
    try {
      const r = await api<{ comments: Post['comments'] }>(`/api/comments/post/${p.id}`, { method: 'POST', body: { text: text.trim(), parent_id: replyTo } });
      setComments(r.comments);
      sync({ ...p, comment_count: (r.comments || []).length });
      setText(''); setReplyTo(null);
    } catch (e: any) { showToast(e.message); } finally { setBusy(false); }
  };
  const likeComment = async (id: string) => {
    try { const r = await api<{ comments: Post['comments'] }>(`/api/comments/${id}/like`, { method: 'POST' }); setComments(r.comments); } catch {}
  };
  const vote = async (option: number) => {
    try {
      const r = await api<{ poll: Post['poll'] }>(`/api/posts/${p.id}/poll/vote`, { method: 'POST', body: { option } });
      sync({ ...p, poll: r.poll });
      showToast('Vote counted 🗳️');
    } catch (e: any) { showToast(e.message); }
  };
  const doAction = async (path: string, method = 'POST', body?: any, msg = 'Done') => {
    setShowMenu(false);
    try { await api(path, { method, body }); showToast(msg); refreshAll(); }
    catch (e: any) { showToast(e.message); }
  };
  const share = async () => {
    try {
      await api(`/api/posts/${p.id}/share`, { method: 'POST' });
      await Share.share({ message: `${p.caption || 'A moment on Chitra'} — chitra://post/${p.id}` });
    } catch {}
  };
  const mine = me?.id === p.user?.id;
  const media = p.media || [];
  const uri = mediaUrl(media[mediaIndex]);

  return (
    <View style={[styles.card, { backgroundColor: t.bg, borderBottomColor: t.border }]}>
      {/* Header */}
      <View style={styles.header}>
        <Pressable style={styles.headerUser} onPress={() => onOpenProfile?.(p.user.id)}>
          <Avatar user={p.user} size={36} ring={p.user.verified ? t.accent : undefined} />
          <View style={{ marginLeft: 10 }}>
            <View style={{ flexDirection: 'row', alignItems: 'center' }}>
              <Text style={[styles.username, { color: t.text }]}>{p.user.username}</Text>
              {p.user.verified && <VerifiedBadge />}
              {p.user.badge ? <Text style={[styles.badge, { color: t.accent2 }]}> · {p.user.badge}</Text> : null}
            </View>
            <View style={{ flexDirection: 'row', alignItems: 'center', gap: 5 }}>
              {!!p.location && <><MapPin size={10} color={t.muted} /><Text style={[styles.meta, { color: t.muted }]}>{p.location}</Text></>}
              {!!p.mood && <Text style={[styles.meta, { color: t.accent }]}> ✨ {p.mood}</Text>}
              <Text style={[styles.meta, { color: t.muted }]}>· {timeAgo(p.created_at)}</Text>
            </View>
          </View>
        </Pressable>
        <Pressable onPress={() => setShowMenu(true)} style={{ padding: 6 }}>
          <MoreHorizontal size={20} color={t.text} />
        </Pressable>
      </View>

      {/* Media / Poll / Text */}
      {media.length > 0 ? (
        <View style={styles.mediaWrap}>
          <Pressable onPress={toggleLike} style={styles.mediaPress}>
            <Image source={{ uri }} style={styles.media} resizeMode="cover" />
          </Pressable>
          {media.length > 1 && (
            <>
              <Pressable onPress={() => setMediaIndex(Math.max(0, mediaIndex - 1))} style={[styles.arrow, styles.arrowLeft]}>
                <ChevronLeft size={20} color="#FFF" />
              </Pressable>
              <Pressable onPress={() => setMediaIndex(Math.min(media.length - 1, mediaIndex + 1))} style={[styles.arrow, styles.arrowRight]}>
                <ChevronRight size={20} color="#FFF" />
              </Pressable>
              <View style={styles.dots}>{media.map((_, i) => <View key={i} style={[styles.dot, { opacity: i === mediaIndex ? 1 : 0.4 }]} />)}</View>
            </>
          )}
          {!!p.alt_text && <Text style={[styles.alt, { color: t.muted }]}>Alt: {p.alt_text}</Text>}
        </View>
      ) : p.type === 'poll' && p.poll ? (
        <View style={[styles.pollBox, { backgroundColor: t.surface }]}>
          <Text style={[styles.pollQ, { color: t.text }]}>{p.poll.question}</Text>
          {p.poll.options.map((o, i) => {
            const total = p.poll!.options.reduce((s, x) => s + x.votes, 0) || 1;
            const pct = Math.round((o.votes / total) * 100);
            const voted = !!p.poll?.voters?.length;
            return (
              <Pressable key={i} onPress={() => !voted && vote(i)} style={[styles.pollOpt, { backgroundColor: t.bg, borderColor: t.border, overflow: 'hidden' }]}>
                {voted && <View style={[styles.pollFill, { width: `${pct}%`, backgroundColor: t.accentSoft }]} />}
                <View style={{ flexDirection: 'row', justifyContent: 'space-between', paddingHorizontal: 12, paddingVertical: 11 }}>
                  <Text style={{ color: t.text, fontWeight: '600' }}>{o.text}</Text>
                  {voted && <Text style={{ color: t.accent, fontWeight: '700' }}>{pct}%</Text>}
                </View>
              </Pressable>
            );
          })}
          <Text style={[styles.meta, { color: t.muted, textAlign: 'center', marginTop: 6 }]}>{p.poll.voters?.length || 0} votes</Text>
        </View>
      ) : (
        <View style={[styles.textPost, { backgroundColor: t.surface }]}>
          <Sparkles size={26} color={t.accent} />
          <Text style={[styles.textPostBody, { color: t.text }]}>{p.caption}</Text>
        </View>
      )}

      {/* Actions */}
      <View style={[styles.actions, hideActions && { display: 'none' }]}>
        <View style={{ flexDirection: 'row', alignItems: 'center', gap: 14 }}>
          <Pressable onPress={toggleLike} style={{ flexDirection: 'row', alignItems: 'center', gap: 5 }}>
            <Heart size={24} color={p.liked ? t.danger : t.text} fill={p.liked ? t.danger : 'none'} />
            {p.like_count !== null && <Text style={[styles.count, { color: t.text }]}>{p.like_count}</Text>}
          </Pressable>
          <Pressable onPress={() => (onOpenComments ? onOpenComments(p) : setShowComments(true))} style={{ flexDirection: 'row', alignItems: 'center', gap: 5 }}>
            <MessageCircle size={23} color={t.text} />
            <Text style={[styles.count, { color: t.text }]}>{p.comment_count}</Text>
          </Pressable>
          <Pressable onPress={share}><Send size={22} color={t.text} /></Pressable>
        </View>
        <Pressable onPress={openCollections}>
          <Bookmark size={23} color={p.saved ? t.accent : t.text} fill={p.saved ? t.accent : 'none'} />
        </Pressable>
      </View>

      {/* Caption */}
      {p.type !== 'text' && !!p.caption && (
        <View style={styles.captionWrap}>
          <Text style={[styles.caption, { color: t.text }]} numberOfLines={3}>
            <Text style={{ fontWeight: '700' }}>{p.user.username}</Text>  {p.caption}
          </Text>
          {!!p.hashtags?.length && <Text style={{ color: t.accent, fontSize: 12, marginTop: 3 }}>{p.hashtags.map(h => `#${h}`).join(' ')}</Text>}
          {!!p.tagged_users?.length && <Text style={{ color: t.muted, fontSize: 12, marginTop: 2 }}>With {p.tagged_users.map(u => `@${u.username}`).join(', ')}</Text>}
          {!!p.sound && <Text style={{ color: t.muted, fontSize: 12, marginTop: 2 }}>♫ {p.sound}</Text>}
        </View>
      )}
      {p.comment_count > 0 && (
        <Pressable onPress={() => (onOpenComments ? onOpenComments(p) : setShowComments(true))}>
          <Text style={[styles.viewComments, { color: t.muted }]}>View all {p.comment_count} comments</Text>
        </Pressable>
      )}

      {/* Comments modal */}
      <Modal visible={showComments} animationType="slide" onRequestClose={() => setShowComments(false)}>
        <View style={[styles.modal, { backgroundColor: t.bg }]}>
          <View style={[styles.modalHeader, { borderBottomColor: t.border }]}>
            <Text style={[styles.modalTitle, { color: t.text }]}>Comments</Text>
            <Pressable onPress={() => setShowComments(false)}><X size={22} color={t.text} /></Pressable>
          </View>
          <ScrollView style={{ flex: 1 }}>
            {p.caption ? (
              <View style={styles.commentRow}>
                <Avatar user={p.user} size={32} />
                <View style={{ flex: 1, marginLeft: 10 }}>
                  <Text style={{ color: t.text, fontSize: 13 }}><Text style={{ fontWeight: '700' }}>{p.user.username}</Text>  {p.caption}</Text>
                  <Text style={[styles.meta, { color: t.muted }]}>{timeAgo(p.created_at)}</Text>
                </View>
              </View>
            ) : null}
            {(comments || []).map(c => (
              <View key={c.id} style={styles.commentRow}>
                <Avatar user={c.user} size={32} />
                <View style={{ flex: 1, marginLeft: 10 }}>
                  <View style={{ flexDirection: 'row', alignItems: 'center', gap: 5 }}>
                    <Text style={{ color: t.text, fontWeight: '700', fontSize: 13 }}>{c.user.username}</Text>
                    {c.pinned && <Pin size={11} color={t.accent} />}
                  </View>
                  <Text style={{ color: t.text, fontSize: 13 }}>{c.text}</Text>
                  <View style={{ flexDirection: 'row', gap: 14, marginTop: 4 }}>
                    <Text style={[styles.meta, { color: t.muted }]}>{timeAgo(c.created_at)}</Text>
                    <Pressable onPress={() => { setReplyTo(c.id); setText(`@${c.user.username} `); }}>
                      <Text style={[styles.meta, { color: t.muted }]}>Reply</Text>
                    </Pressable>
                    {c.like_count > 0 && <Text style={[styles.meta, { color: t.muted }]}>{c.like_count} ♥</Text>}
                  </View>
                </View>
                <Pressable onPress={() => likeComment(c.id)} style={{ padding: 6 }}>
                  <Heart size={15} color={c.liked ? t.danger : t.muted} fill={c.liked ? t.danger : 'none'} />
                </Pressable>
              </View>
            ))}
          </ScrollView>
          {replyTo && <Text style={{ color: t.accent, paddingHorizontal: 14, fontSize: 12 }}>Replying to a comment</Text>}
          <View style={[styles.inputRow, { borderTopColor: t.border }]}>
            <TextInput value={text} onChangeText={setText} placeholder="Add a comment…" placeholderTextColor={t.muted}
              style={[styles.input, { color: t.text, backgroundColor: t.surface }]} />
            <Pressable onPress={postComment} style={{ padding: 8 }}><Send size={20} color={t.accent} /></Pressable>
          </View>
        </View>
      </Modal>

      {/* More menu */}
      <Modal visible={showMenu} transparent animationType="fade" onRequestClose={() => setShowMenu(false)}>
        <Pressable style={styles.overlay} onPress={() => setShowMenu(false)}>
          <View style={[styles.sheet, { backgroundColor: t.surface }]}>
            <Btn title="Cancel" variant="ghost" onPress={() => setShowMenu(false)} />
            <MenuRow icon={<Copy size={18} color={t.text} />} label="Copy link" onPress={() => { setShowMenu(false); showToast('Link copied chitra://post/' + p.id); }} />
            <MenuRow icon={<EyeOff size={18} color={t.text} />} label="Not interested" onPress={() => doAction(`/api/posts/${p.id}/not-interested`, 'POST', {}, 'We’ll show fewer posts like this')} />
            <MenuRow icon={<EyeOff size={18} color={t.text} />} label="Hide post" onPress={() => doAction(`/api/posts/${p.id}/hide`, 'POST', {}, 'Post hidden')} />
            <MenuRow icon={<Flag size={18} color={t.danger} />} label="Report post" warning onPress={() => doAction(`/api/posts/${p.id}/report`, 'POST', { reason: 'inappropriate' }, 'Report submitted')} />
            {mine && <>
              <MenuRow icon={<Pin size={18} color={t.text} />} label={p.pinned ? 'Unpin post' : 'Pin to profile'} onPress={() => doAction(`/api/posts/${p.id}`, 'PATCH', { pinned: !p.pinned }, 'Updated')} />
              <MenuRow icon={<Archive size={18} color={t.text} />} label={p.archived ? 'Unarchive' : 'Archive'} onPress={() => doAction(`/api/posts/${p.id}`, 'PATCH', { archived: !p.archived }, 'Archived')} />
              <MenuRow icon={<Trash2 size={18} color={t.danger} />} label="Delete post" warning onPress={() => doAction(`/api/posts/${p.id}`, 'DELETE', undefined, 'Post deleted')} />
            </>}
          </View>
        </Pressable>
      </Modal>

      {/* Collections picker */}
      <Modal visible={showCollections} transparent animationType="fade" onRequestClose={() => setShowCollections(false)}>
        <Pressable style={styles.overlay} onPress={() => setShowCollections(false)}>
          <View style={[styles.sheet, { backgroundColor: t.surface }]}>
            <Text style={[styles.modalTitle, { color: t.text, marginBottom: 8 }]}>Save to collection</Text>
            <MenuRow icon={<Bookmark size={18} color={t.text} />} label="Remove from saved" onPress={() => toggleSave()} />
            {collections.map(c => (
              <MenuRow key={c.id} icon={<Text>{c.emoji}</Text>} label={c.name} onPress={() => toggleSave(c.id)} />
            ))}
          </View>
        </Pressable>
      </Modal>
    </View>
  );
}

function MenuRow({ icon, label, onPress, warning }: { icon: React.ReactNode; label: string; onPress: () => void; warning?: boolean }) {
  const t = useAppTheme();
  return (
    <Pressable onPress={onPress} style={({ pressed }) => [styles.menuRow, { backgroundColor: pressed ? t.surface2 : 'transparent' }]}>
      {icon}
      <Text style={[styles.menuLabel, { color: warning ? t.danger : t.text }]}>{label}</Text>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  card: { borderBottomWidth: 1, paddingBottom: 8 },
  header: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', paddingHorizontal: 12, paddingVertical: 10 },
  headerUser: { flexDirection: 'row', alignItems: 'center', flex: 1 },
  username: { fontWeight: '700', fontSize: 14 },
  badge: { fontSize: 11, fontWeight: '600' },
  meta: { fontSize: 11 },
  mediaWrap: { position: 'relative', width: W, height: Math.min(W * 1.15, 460) },
  mediaPress: { width: '100%', height: '100%' },
  media: { width: '100%', height: '100%' },
  arrow: { position: 'absolute', top: '45%', width: 32, height: 32, borderRadius: 16, backgroundColor: 'rgba(0,0,0,0.4)', alignItems: 'center', justifyContent: 'center' },
  arrowLeft: { left: 10 }, arrowRight: { right: 10 },
  dots: { position: 'absolute', bottom: 10, alignSelf: 'center', flexDirection: 'row', gap: 5 },
  dot: { width: 6, height: 6, borderRadius: 3, backgroundColor: '#FFF' },
  alt: { position: 'absolute', bottom: 8, left: 10, fontSize: 10, color: '#DDD' },
  pollBox: { padding: 16, gap: 8 },
  pollQ: { fontSize: 16, fontWeight: '700', marginBottom: 4 },
  pollOpt: { borderRadius: 10, borderWidth: 1 },
  pollFill: { position: 'absolute', left: 0, top: 0, bottom: 0 },
  textPost: { margin: 12, borderRadius: 16, padding: 20, alignItems: 'center', gap: 10, minHeight: 140, justifyContent: 'center' },
  textPostBody: { fontSize: 17, fontWeight: '600', textAlign: 'center', lineHeight: 24 },
  actions: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', paddingHorizontal: 12, paddingTop: 10 },
  count: { fontSize: 13, fontWeight: '600' },
  captionWrap: { paddingHorizontal: 14, paddingTop: 6 },
  caption: { fontSize: 13, lineHeight: 19 },
  viewComments: { fontSize: 13, paddingHorizontal: 14, paddingTop: 6 },
  modal: { flex: 1 },
  modalHeader: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center', padding: 14, borderBottomWidth: 1 },
  modalTitle: { fontSize: 16, fontWeight: '700' },
  commentRow: { flexDirection: 'row', paddingHorizontal: 14, paddingVertical: 9, gap: 4 },
  inputRow: { flexDirection: 'row', alignItems: 'center', borderTopWidth: 1, paddingHorizontal: 10, paddingVertical: 8, gap: 6 },
  input: { flex: 1, borderRadius: 20, paddingHorizontal: 14, paddingVertical: 9, fontSize: 14 },
  overlay: { flex: 1, backgroundColor: 'rgba(0,0,0,0.45)', justifyContent: 'flex-end' },
  sheet: { borderTopLeftRadius: 20, borderTopRightRadius: 20, paddingBottom: 30 },
  menuRow: { flexDirection: 'row', alignItems: 'center', gap: 14, paddingVertical: 13, paddingHorizontal: 20 },
  menuLabel: { fontSize: 15, fontWeight: '600' },
});
