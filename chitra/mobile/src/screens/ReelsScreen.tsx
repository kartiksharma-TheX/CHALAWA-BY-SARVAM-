import React, { useCallback, useEffect, useState } from 'react';
import { Dimensions, FlatList, Image, Pressable, StyleSheet, Text, View } from 'react-native';
import { Heart, MessageCircle, Send, Bookmark, Music2, Sparkles } from 'lucide-react-native';
import { api, mediaUrl, timeAgo } from '../api';
import { useApp } from '../store';
import { useAppTheme } from '../theme';
import { Avatar, EmptyState, VerifiedBadge } from '../components/ui';
import type { Post } from '../types';

const H = Dimensions.get('window').height;

export function ReelsScreen({ onOpenProfile, onOpenComments, onOpenCreate }: {
  onOpenProfile: (id: string) => void;
  onOpenComments: (post: Post) => void;
  onOpenCreate: (initial?: any) => void;
}) {
  const t = useAppTheme();
  const { showToast, haptic, refreshTick } = useApp();
  const [reels, setReels] = useState<Post[]>([]);
  const [tracks, setTracks] = useState<any[]>([]);
  const [trackIdx, setTrackIdx] = useState(0);

  const load = useCallback(async () => {
    try {
      const [r, tr] = await Promise.all([api('/api/reels/feed?limit=20'), api('/api/reels/tracks')]);
      setReels(r.reels || []); setTracks(tr.tracks || []);
    } catch {}
  }, []);
  useEffect(() => { load(); }, [load, refreshTick]);

  const like = async (p: Post) => {
    haptic();
    try {
      const r = await api(`/api/posts/${p.id}/like`, { method: 'POST' });
      setReels(prev => prev.map(x => x.id === p.id ? { ...x, liked: r.liked, like_count: r.like_count } : x));
    } catch {}
  };
  const save = async (p: Post) => {
    try {
      const r = await api(`/api/posts/${p.id}/save`, { method: 'POST' });
      setReels(prev => prev.map(x => x.id === p.id ? { ...x, saved: r.saved } : x));
      showToast(r.saved ? 'Saved 🔖' : 'Unsaved');
    } catch {}
  };

  return (
    <View style={{ flex: 1, backgroundColor: '#000' }}>
      <View style={styles.top}>
        <Text style={styles.brand}><Text style={{ color: t.accent2 }}>Chitra</Text> Reels</Text>
        <Pressable onPress={() => onOpenCreate({ type: 'reel' })} style={{ padding: 6 }}>
          <Sparkles size={22} color="#FFF" />
        </Pressable>
      </View>
      <FlatList
        data={reels}
        keyExtractor={p => p.id}
        pagingEnabled
        showsVerticalScrollIndicator={false}
        onMomentumScrollEnd={e => setTrackIdx(Math.floor(e.nativeEvent.contentOffset.y / H) % Math.max(1, tracks.length))}
        renderItem={({ item }) => (
          <View style={[styles.slide, { height: H - 90 }]}>
            {item.media[0] ? <Image source={{ uri: mediaUrl(item.media[0]) }} style={styles.image} resizeMode="cover" /> : null}
            <View style={styles.gradient} />
            <View style={styles.rightActions}>
              <Pressable onPress={() => onOpenProfile(item.user.id)} style={styles.action}>
                <Avatar user={item.user} size={42} ring="#FFF" />
              </Pressable>
              <Pressable onPress={() => like(item)} style={styles.action}>
                <Heart size={28} color={item.liked ? '#FF3B5C' : '#FFF'} fill={item.liked ? '#FF3B5C' : 'none'} />
                <Text style={styles.actionText}>{item.like_count ?? '—'}</Text>
              </Pressable>
              <Pressable onPress={() => onOpenComments(item)} style={styles.action}>
                <MessageCircle size={28} color="#FFF" />
                <Text style={styles.actionText}>{item.comment_count}</Text>
              </Pressable>
              <Pressable onPress={() => { api(`/api/posts/${item.id}/share`, { method: 'POST' }).catch(() => {}); showToast('Reel shared ↗️'); }} style={styles.action}>
                <Send size={26} color="#FFF" />
                <Text style={styles.actionText}>{item.share_count}</Text>
              </Pressable>
              <Pressable onPress={() => save(item)} style={styles.action}>
                <Bookmark size={26} color={item.saved ? t.accent2 : '#FFF'} fill={item.saved ? t.accent2 : 'none'} />
              </Pressable>
            </View>
            <View style={styles.bottom}>
              <Pressable onPress={() => onOpenProfile(item.user.id)} style={{ flexDirection: 'row', alignItems: 'center', gap: 6 }}>
                <Text style={{ color: '#FFF', fontWeight: '800', fontSize: 15 }}>{item.user.username}</Text>
                {item.user.verified && <VerifiedBadge />}
                <Text style={{ color: '#DDD', fontSize: 12 }}>· {timeAgo(item.created_at)}</Text>
              </Pressable>
              <Text style={styles.caption} numberOfLines={3}>{item.caption}</Text>
              <Pressable onPress={() => onOpenCreate({ remixOf: item.id, sound: item.sound, type: 'reel' })} style={styles.track}>
                <Music2 size={14} color="#FFF" />
                <Text style={{ color: '#FFF', fontSize: 12 }}>{item.sound || tracks[trackIdx]?.title || 'Original audio'}</Text>
                <Text style={{ color: '#FFF', fontSize: 11, opacity: 0.8 }}> · Remix</Text>
              </Pressable>
            </View>
          </View>
        )}
        ListEmptyComponent={<EmptyState icon="🎬" title="No reels yet" subtitle="Create the first reel with the + button." />}
      />
    </View>
  );
}

const styles = StyleSheet.create({
  top: { height: 48, flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', paddingHorizontal: 14, backgroundColor: '#000' },
  brand: { color: '#FFF', fontSize: 20, fontWeight: '900' },
  slide: { width: Dimensions.get('window').width, justifyContent: 'flex-end', overflow: 'hidden' },
  image: { position: 'absolute', top: 0, left: 0, right: 0, bottom: 0 },
  gradient: { position: 'absolute', top: 0, left: 0, right: 0, bottom: 0, backgroundColor: 'rgba(0,0,0,0.28)' },
  rightActions: { position: 'absolute', right: 10, bottom: 90, gap: 16, alignItems: 'center' },
  action: { alignItems: 'center', gap: 4 },
  actionText: { color: '#FFF', fontSize: 12, fontWeight: '700' },
  bottom: { paddingHorizontal: 14, paddingBottom: 24, gap: 6 },
  caption: { color: '#FFF', fontSize: 14, lineHeight: 20 },
  track: { flexDirection: 'row', alignItems: 'center', gap: 6, marginTop: 4 },
});
