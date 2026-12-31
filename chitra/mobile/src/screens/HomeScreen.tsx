import React, { useCallback, useEffect, useState } from 'react';
import { ActivityIndicator, FlatList, Pressable, RefreshControl, ScrollView, StyleSheet, Text, View } from 'react-native';
import { Sparkles, SlidersHorizontal } from 'lucide-react-native';
import { api } from '../api';
import { useApp } from '../store';
import { useAppTheme } from '../theme';
import { Chip, EmptyState } from '../components/ui';
import { PostCard } from '../components/PostCard';
import { StoryBar } from '../components/StoryBar';
import type { Post, StoryGroup } from '../types';

const MODES = [
  { id: 'for_you', label: 'For You', emoji: '✨' },
  { id: 'following', label: 'Following', emoji: '👥' },
  { id: 'recent', label: 'Latest', emoji: '🕒' },
  { id: 'reels', label: 'Reels', emoji: '🎬' },
];
const MOODS = ['', 'happy', 'chill', 'dreamy', 'bold', 'cozy', 'moody', 'grateful', 'adventurous'];

export function HomeScreen({ onOpenProfile, onOpenCreate, onOpenStoryCreate, onOpenChat, onOpenComments, onOpenExtras }: {
  onOpenProfile: (id: string) => void;
  onOpenCreate: (initial?: any) => void;
  onOpenStoryCreate: () => void;
  onOpenChat: (id: string) => void;
  onOpenComments: (post: Post) => void;
  onOpenExtras?: () => void;
}) {
  const t = useAppTheme();
  const { settings, updateSettings, refreshTick, showToast } = useApp();
  const [mode, setMode] = useState(settings.feed_mode || 'for_you');
  const [mood, setMood] = useState('');
  const [showMoods, setShowMoods] = useState(false);
  const [posts, setPosts] = useState<Post[]>([]);
  const [groups, setGroups] = useState<StoryGroup[]>([]);
  const [loading, setLoading] = useState(true);
  const [refreshing, setRefreshing] = useState(false);
  const [offset, setOffset] = useState(0);

  const loadStories = useCallback(async () => {
    try { const r = await api<{ groups: StoryGroup[] }>('/api/stories/feed'); setGroups(r.groups || []); } catch {}
  }, []);
  const loadPosts = useCallback(async (reset = true, nextOffset = 0) => {
    if (reset) setLoading(true);
    try {
      const params = new URLSearchParams({ mode: mood ? 'mood' : mode, limit: '12', offset: String(nextOffset) });
      if (mood) params.set('mood', mood);
      const r = await api<{ posts: Post[] }>(`/api/posts?${params}`);
      setPosts(prev => reset ? (r.posts || []) : [...prev, ...(r.posts || [])]);
      setOffset(nextOffset + (r.posts?.length || 0));
    } catch (e: any) { showToast(e.message); }
    finally { setLoading(false); setRefreshing(false); }
  }, [mode, mood, showToast]);

  useEffect(() => { loadStories(); }, [loadStories, refreshTick]);
  useEffect(() => { loadPosts(true, 0); }, [loadPosts, refreshTick]);
  const switchMode = (m: string) => { setMode(m); updateSettings({ feed_mode: m }); };

  return (
    <View style={{ flex: 1, backgroundColor: t.bg }}>
      <View style={[styles.topBar, { borderBottomColor: t.border }]}>
        <Text style={[styles.logo, { color: t.text }]}><Text style={{ color: t.accent }}>Chitra</Text><Text style={{ color: t.accent2 }}>.</Text></Text>
        <Pressable onPress={() => setShowMoods(!showMoods)} style={{ flexDirection: 'row', alignItems: 'center', gap: 6, padding: 6 }}>
          <Sparkles size={16} color={t.accent} />
          <Text style={{ color: t.accent, fontWeight: '700', fontSize: 13 }}>{mood ? `#${mood}` : 'Moods'}</Text>
        </Pressable>
      </View>
      <ScrollView horizontal showsHorizontalScrollIndicator={false} style={[styles.modeBar, { borderBottomColor: t.border }]} contentContainerStyle={{ paddingHorizontal: 10, paddingVertical: 8 }}>
        {MODES.map(m => <Chip key={m.id} label={m.label} emoji={m.emoji} active={!mood && mode === m.id} onPress={() => { setMood(''); switchMode(m.id); }} />)}
      </ScrollView>
      {showMoods && (
        <ScrollView horizontal showsHorizontalScrollIndicator={false} style={{ borderBottomWidth: 1, borderBottomColor: t.border }} contentContainerStyle={{ paddingHorizontal: 10, paddingVertical: 6 }}>
          {MOODS.map(m => <Chip key={m || 'all'} label={m || 'All moods'} active={mood === m} onPress={() => { setMood(m); setShowMoods(false); }} />)}
        </ScrollView>
      )}
      <StoryBar groups={groups} onRefresh={loadStories} onCreate={onOpenStoryCreate} onOpenProfile={onOpenProfile} />
      <FlatList
        data={posts}
        keyExtractor={(p) => p.id}
        renderItem={({ item }) => (
          <PostCard post={item} onOpenProfile={onOpenProfile} onOpenChat={onOpenChat}
            onOpenComments={onOpenComments} onOpenPost={(p) => onOpenCreate({ remixOf: p.id, sound: p.sound })} />
        )}
        refreshControl={<RefreshControl refreshing={refreshing} onRefresh={() => { setRefreshing(true); loadStories(); loadPosts(true, 0); }} tintColor={t.accent} />}
        onEndReached={() => { if (posts.length >= 12) loadPosts(false, offset); }}
        onEndReachedThreshold={0.6}
        ListFooterComponent={loading ? <ActivityIndicator color={t.accent} style={{ margin: 16 }} /> : <View />}
        ListEmptyComponent={!loading ? <EmptyState icon="📷" title="Nothing here yet" subtitle="Follow some creators or share your first moment." /> : <View />}
      />
    </View>
  );
}

const styles = StyleSheet.create({
  topBar: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', paddingHorizontal: 14, height: 50, borderBottomWidth: 1 },
  logo: { fontSize: 26, fontWeight: '900', letterSpacing: -0.8 },
  modeBar: { borderBottomWidth: 1 },
});
