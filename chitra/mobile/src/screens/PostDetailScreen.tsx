import React, { useCallback, useEffect, useState } from 'react';
import { Alert, FlatList, Image, Pressable, StyleSheet, Text, TextInput, View } from 'react-native';
import { ChevronLeft, Heart, Send, AtSign, Pin, Trash2, Smile } from 'lucide-react-native';
import { api, mediaUrl, timeAgo } from '../api';
import { useApp } from '../store';
import { useAppTheme } from '../theme';
import { Avatar, EmptyState, VerifiedBadge } from '../components/ui';
import { PostCard } from '../components/PostCard';
import type { Comment, Post } from '../types';

export function PostDetailScreen({ postId, onBack, onOpenProfile, onOpenChat }: {
  postId: string; onBack: () => void; onOpenProfile: (id: string) => void; onOpenChat: (id: string) => void;
}) {
  const t = useAppTheme();
  const { user, showToast, haptic, refreshAll } = useApp();
  const [post, setPost] = useState<Post | null>(null);
  const [comments, setComments] = useState<Comment[]>([]);
  const [text, setText] = useState('');
  const [replyTo, setReplyTo] = useState<Comment | null>(null);

  const load = useCallback(async () => {
    try {
      const [p, c] = await Promise.all([api(`/api/posts/${postId}`), api(`/api/comments/post/${postId}`)]);
      setPost(p.post || p); setComments(c.comments || []);
    } catch (e: any) { showToast(e.message); }
  }, [postId, showToast]);
  useEffect(() => { load(); }, [load]);

  const send = async () => {
    const body = text.trim();
    if (!body || !post) return;
    setText(''); haptic();
    try {
      const r = await api(`/api/comments/post/${post.id}`, { method: 'POST', body: { text: body, parent_id: replyTo?.id || null } });
      setComments(prev => [r.comment, ...prev]); setReplyTo(null); load(); refreshAll();
    } catch (e: any) { showToast(e.message); }
  };
  const like = async (c: Comment) => {
    try { const r = await api(`/api/comments/${c.id}/like`, { method: 'POST' }); setComments(prev => prev.map(x => x.id === c.id ? { ...x, liked: r.liked, like_count: r.like_count } : x)); }
    catch (e: any) { showToast(e.message); }
  };
  const manage = (c: Comment) => Alert.alert('Comment', 'What would you like to do?', [
    ...(c.user.id === user?.id ? [
      { text: 'Delete', style: 'destructive' as const, onPress: async () => { await api(`/api/comments/${c.id}`, { method: 'DELETE' }).catch(() => {}); load(); } },
    ] : []),
    ...(post?.user.id === user?.id ? [
      { text: c.pinned ? 'Unpin' : 'Pin comment', onPress: async () => { await api(`/api/comments/${c.id}/pin`, { method: 'POST' }).catch(() => {}); load(); showToast(c.pinned ? 'Unpinned' : 'Pinned 📌'); } },
      { text: c.hidden ? 'Unhide' : 'Hide comment', onPress: async () => { await api(`/api/comments/${c.id}/hide`, { method: 'POST' }).catch(() => {}); load(); showToast('Updated'); } },
    ] : []),
    { text: 'Reply', onPress: () => setReplyTo(c) },
    { text: 'Cancel', style: 'cancel' as const },
  ]);

  if (!post) return <EmptyState icon="🔍" title="Loading post…" />;

  return (
    <View style={{ flex: 1, backgroundColor: t.bg }}>
      <View style={[styles.header, { borderBottomColor: t.border }]}>
        <Pressable onPress={onBack} style={{ padding: 6 }}><ChevronLeft size={24} color={t.text} /></Pressable>
        <Text style={[styles.title, { color: t.text }]}>{post.comments_disabled ? 'Post' : 'Comments'}</Text>
        <View style={{ width: 34 }} />
      </View>
      <FlatList
        data={comments}
        keyExtractor={c => c.id}
        ListHeaderComponent={
          <PostCard post={post} onOpenProfile={onOpenProfile} onOpenChat={onOpenChat}
            onOpenPost={(p) => { setPost(p); load(); }} hideActions />
        }
        renderItem={({ item }) => (
          <View style={styles.commentRow}>
            <Pressable onPress={() => onOpenProfile(item.user.id)}>
              <Avatar user={item.user} size={34} />
            </Pressable>
            <View style={{ flex: 1, marginLeft: 10 }}>
              <View style={{ flexDirection: 'row', alignItems: 'center', gap: 6 }}>
                <Text style={{ color: t.text, fontWeight: '700', fontSize: 13 }}>{item.user.username}</Text>
                {item.user.verified && <VerifiedBadge />}
                {item.pinned && <Pin size={11} color={t.accent} />}
                <Text style={{ color: t.muted, fontSize: 11, marginLeft: 'auto' }}>{timeAgo(item.created_at)}</Text>
              </View>
              <Text style={{ color: t.text, fontSize: 14, lineHeight: 19, marginTop: 2 }}>{item.text}</Text>
              <View style={{ flexDirection: 'row', alignItems: 'center', gap: 14, marginTop: 6 }}>
                <Pressable onPress={() => like(item)} style={{ flexDirection: 'row', alignItems: 'center', gap: 4 }}>
                  <Heart size={13} color={item.liked ? '#FF3B5C' : t.muted} fill={item.liked ? '#FF3B5C' : 'none'} />
                  <Text style={{ color: t.muted, fontSize: 11 }}>{item.like_count || ''}</Text>
                </Pressable>
                <Pressable onPress={() => setReplyTo(item)}><Text style={{ color: t.muted, fontSize: 11 }}>Reply</Text></Pressable>
                <Pressable onPress={() => manage(item)}><Text style={{ color: t.muted, fontSize: 11 }}>•••</Text></Pressable>
              </View>
            </View>
          </View>
        )}
        ListEmptyComponent={<EmptyState icon="💬" title="No comments yet" subtitle="Be the first to say something nice." />}
      />
      {!post.comments_disabled ? (
        <View style={[styles.composer, { borderTopColor: t.border }]}>
          {replyTo && (
            <View style={{ paddingHorizontal: 12, paddingTop: 8 }}>
              <Text style={{ color: t.muted, fontSize: 11 }}>Replying to @{replyTo.user.username} · <Text style={{ color: t.accent }} onPress={() => setReplyTo(null)}>cancel</Text></Text>
            </View>
          )}
          <View style={{ flexDirection: 'row', alignItems: 'center', paddingHorizontal: 8, paddingVertical: 6, gap: 6 }}>
            <AtSign size={18} color={t.muted} />
            <TextInput value={text} onChangeText={setText} placeholder="Add a comment…" placeholderTextColor={t.muted}
              style={{ flex: 1, color: t.text, fontSize: 14, paddingHorizontal: 6 }} onSubmitEditing={send} />
            <Pressable onPress={send} disabled={!text.trim()} style={{ padding: 6 }}>
              <Send size={20} color={text.trim() ? t.accent : t.muted} />
            </Pressable>
          </View>
        </View>
      ) : (
        <View style={[styles.composer, { borderTopColor: t.border, padding: 14 }]}>
          <Text style={{ color: t.muted, textAlign: 'center', fontSize: 13 }}>Comments are turned off for this post</Text>
        </View>
      )}
    </View>
  );
}

const styles = StyleSheet.create({
  header: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', paddingHorizontal: 8, height: 50, borderBottomWidth: 1 },
  title: { fontSize: 17, fontWeight: '800' },
  commentRow: { flexDirection: 'row', paddingHorizontal: 14, paddingVertical: 10 },
  composer: { borderTopWidth: 1 },
});
