import React, { useEffect, useState } from 'react';
import { FlatList, Image, Pressable, ScrollView, StyleSheet, Text, TextInput, View } from 'react-native';
import { Search, X, TrendingUp, Clock, Trash2 } from 'lucide-react-native';
import { api, mediaUrl } from '../api';
import { useAppTheme } from '../theme';
import { Avatar, Chip, EmptyState, VerifiedBadge } from '../components/ui';
import type { Post, User } from '../types';

export function ExploreScreen({ onOpenProfile, onOpenHashtag, onOpenPost }: {
  onOpenProfile: (id: string) => void;
  onOpenHashtag?: (tag: string) => void;
  onOpenPost: (post: Post) => void;
}) {
  const t = useAppTheme();
  const [q, setQ] = useState('');
  const [results, setResults] = useState<{ users: User[]; posts: Post[]; hashtags: any[]; sounds: any[] } | null>(null);
  const [trending, setTrending] = useState<any>(null);
  const [recent, setRecent] = useState<string[]>([]);

  useEffect(() => {
    api('/api/explore/trending').then(setTrending).catch(() => {});
    api('/api/explore/recent-searches').then(r => setRecent(r.queries || [])).catch(() => {});
  }, []);
  useEffect(() => {
    if (!q.trim()) { setResults(null); return; }
    const timer = setTimeout(() => {
      api(`/api/explore/search?q=${encodeURIComponent(q.trim())}`).then(setResults).catch(() => {});
    }, 250);
    return () => clearTimeout(timer);
  }, [q]);

  const searchFor = (term: string) => { setQ(term); api(`/api/explore/search?q=${encodeURIComponent(term)}`).then(setResults).catch(() => {}); };
  const openTag = (tag: string) => { if (onOpenHashtag) onOpenHashtag(tag); else searchFor(tag); };

  return (
    <View style={{ flex: 1, backgroundColor: t.bg }}>
      <View style={[styles.searchBar, { borderBottomColor: t.border }]}>
        <View style={[styles.inputWrap, { backgroundColor: t.surface }]}>
          <Search size={18} color={t.muted} />
          <TextInput value={q} onChangeText={setQ} placeholder="Search people, posts, #tags, audio" placeholderTextColor={t.muted}
            style={[styles.input, { color: t.text }]} />
          {!!q && <Pressable onPress={() => { setQ(''); setResults(null); }}><X size={18} color={t.muted} /></Pressable>}
        </View>
      </View>

      {results ? (
        <ScrollView contentContainerStyle={{ padding: 14 }}>
          {results.users.length > 0 && <>
            <Text style={[styles.section, { color: t.text }]}>People</Text>
            {results.users.map(u => (
              <Pressable key={u.id} onPress={() => onOpenProfile(u.id)} style={styles.userRow}>
                <Avatar user={u} size={44} />
                <View style={{ flex: 1, marginLeft: 12 }}>
                  <View style={{ flexDirection: 'row', alignItems: 'center' }}>
                    <Text style={{ color: t.text, fontWeight: '700' }}>{u.username}</Text>{u.verified && <VerifiedBadge />}
                  </View>
                  <Text style={{ color: t.muted, fontSize: 12 }}>{u.name}</Text>
                </View>
              </Pressable>
            ))}
          </>}
          {results.hashtags.length > 0 && <>
            <Text style={[styles.section, { color: t.text }]}>Hashtags</Text>
            <ScrollView horizontal contentContainerStyle={{ gap: 8 }}>
              {results.hashtags.map(h => <Chip key={h.tag} label={`#${h.tag}`} emoji="🔖" onPress={() => openTag(h.tag)} />)}
            </ScrollView>
          </>}
          {results.posts.length > 0 && <>
            <Text style={[styles.section, { color: t.text }]}>Posts</Text>
            <View style={styles.grid}>
              {results.posts.filter(p => p.media.length).map(p => (
                <Pressable key={p.id} onPress={() => onOpenPost(p)} style={styles.gridCell}>
                  <Image source={{ uri: mediaUrl(p.media[0]) }} style={styles.gridImg} />
                </Pressable>
              ))}
            </View>
          </>}
          {!results.users.length && !results.posts.length && !results.hashtags.length && (
            <EmptyState icon="🔍" title="No results found" subtitle={`Nothing matches "${q}"`} />
          )}
        </ScrollView>
      ) : (
        <ScrollView contentContainerStyle={{ padding: 14 }}>
          {recent.length > 0 && (
            <View style={styles.sectionBox}>
              <View style={{ flexDirection: 'row', justifyContent: 'center', alignItems: 'center' }}>
                <Text style={[styles.section, { color: t.text, marginBottom: 8 }]}>Recent</Text>
                <Pressable onPress={async () => { await api('/api/explore/recent-searches', { method: 'DELETE' }); setRecent([]); }} style={{ marginLeft: 'auto' }}>
                  <Trash2 size={15} color={t.muted} />
                </Pressable>
              </View>
              {recent.map(r => <Pressable key={r} onPress={() => searchFor(r)} style={styles.recentRow}><Clock size={14} color={t.muted} /><Text style={{ color: t.text, marginLeft: 10 }}>{r}</Text></Pressable>)}
            </View>
          )}
          {trending?.topics && <>
            <Text style={[styles.section, { color: t.text }]}>Explore topics</Text>
            <View style={styles.topics}>
              {trending.topics.map((topic: any) => (
                <Pressable key={topic.id} onPress={() => searchFor(topic.name)} style={[styles.topic, { backgroundColor: topic.color + '22', borderColor: topic.color + '55' }]}>
                  <Text style={{ fontSize: 22 }}>{topic.emoji}</Text>
                  <Text style={{ color: t.text, fontWeight: '700', fontSize: 12, marginTop: 4 }}>{topic.name}</Text>
                </Pressable>
              ))}
            </View>
          </>}
          {trending?.hashtags && <>
            <Text style={[styles.section, { color: t.text }]}><TrendingUp size={15} color={t.accent} /> Trending hashtags</Text>
            <ScrollView horizontal contentContainerStyle={{ gap: 8 }}>
              {trending.hashtags.map((h: any) => <Chip key={h.tag} label={`#${h.tag}`} onPress={() => openTag(h.tag)} />)}
            </ScrollView>
          </>}
          {trending?.moods && <>
            <Text style={[styles.section, { color: t.text }]}>Popular moods</Text>
            <ScrollView horizontal contentContainerStyle={{ gap: 8 }}>
              {trending.moods.map((m: any) => <Chip key={m.mood} label={m.mood} emoji="✨" onPress={() => searchFor(m.mood)} />)}
            </ScrollView>
          </>}
        </ScrollView>
      )}
    </View>
  );
}

const styles = StyleSheet.create({
  searchBar: { padding: 10, borderBottomWidth: 1 },
  inputWrap: { flexDirection: 'row', alignItems: 'center', gap: 8, borderRadius: 12, paddingHorizontal: 12, paddingVertical: 9 },
  input: { flex: 1, fontSize: 14 },
  section: { fontSize: 16, fontWeight: '800', marginBottom: 10, marginTop: 6 },
  sectionBox: { marginBottom: 10 },
  userRow: { flexDirection: 'row', alignItems: 'center', paddingVertical: 8 },
  grid: { flexDirection: 'row', flexWrap: 'wrap', gap: 2 },
  gridCell: { width: '32.5%', aspectRatio: 0.8 },
  gridImg: { width: '100%', height: '100%' },
  topics: { flexDirection: 'row', flexWrap: 'wrap', gap: 8 },
  topic: { width: '30%', aspectRatio: 1, borderRadius: 14, borderWidth: 1, alignItems: 'center', justifyContent: 'center' },
  recentRow: { flexDirection: 'row', alignItems: 'center', paddingVertical: 8 },
});
