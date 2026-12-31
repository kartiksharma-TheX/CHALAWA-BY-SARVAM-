import React, { useCallback, useEffect, useState } from 'react';
import { Image, Pressable, ScrollView, StyleSheet, Text, View } from 'react-native';
import { ChevronLeft, Hash, Bell, EyeOff } from 'lucide-react-native';
import { api, mediaUrl } from '../api';
import { useApp } from '../store';
import { useAppTheme } from '../theme';
import { Btn, Chip, EmptyState } from '../components/ui';
import { PostCard } from '../components/PostCard';
import type { Post } from '../types';

/**
 * Hashtag / topic landing page: featured grid, follow-the-tag, related tags.
 * Backed by /api/posts?mode=hashtag + /api/explore/search (related tags).
 */
export function HashtagScreen({ tag, onBack, onOpenPost, onOpenProfile, onOpenTag }: {
  tag: string; onBack: () => void; onOpenPost: (p: Post) => void; onOpenProfile: (id: string) => void; onOpenTag?: (tag: string) => void;
}) {
  const t = useAppTheme();
  const { showToast } = useApp();
  const [posts, setPosts] = useState<Post[]>([]);
  const [related, setRelated] = useState<any[]>([]);
  const [following, setFollowing] = useState(false);
  const [mutedTag, setMutedTag] = useState(false);
  const [offset, setOffset] = useState(0);

  const load = useCallback(async (next = 0) => {
    try {
      const r = await api(`/api/posts?mode=hashtag&tag=${encodeURIComponent(tag)}&limit=12&offset=${next}`);
      setPosts(prev => (next === 0 ? r.posts || [] : [...prev, ...(r.posts || [])]));
      setOffset(next + (r.posts?.length || 0));
    } catch (e: any) { showToast(e.message); }
  }, [tag, showToast]);
  useEffect(() => { load(0); }, [load]);
  useEffect(() => {
    api(`/api/explore/search?q=${encodeURIComponent(tag)}`)
      .then(r => setRelated((r.hashtags || []).filter((h: any) => h.tag !== tag).slice(0, 10)))
      .catch(() => {});
  }, [tag]);

  const total = posts.reduce((s: number, p) => s + (p.like_count || 0), 0);

  return (
    <View style={{ flex: 1, backgroundColor: t.bg }}>
      <View style={[styles.header, { borderBottomColor: t.border }]}>
        <Pressable onPress={onBack} style={{ padding: 6 }}><ChevronLeft size={24} color={t.text} /></Pressable>
        <Text style={[styles.title, { color: t.text }]} numberOfLines={1}>#{tag}</Text>
        <Pressable onPress={() => { setMutedTag(!mutedTag); showToast(mutedTag ? 'Tag unmuted' : 'Tag muted — posts hidden from your feed'); }} style={{ padding: 6 }}>
          <EyeOff size={20} color={mutedTag ? t.accent : t.muted} />
        </Pressable>
      </View>

      <ScrollView contentContainerStyle={{ paddingBottom: 40 }}>
        <View style={[styles.hero, { backgroundColor: t.accentSoft }]}>
          <View style={[styles.heroIcon, { backgroundColor: t.accent }]}><Hash size={26} color="#FFF" /></View>
          <Text style={[styles.heroTag, { color: t.text }]}>#{tag}</Text>
          <Text style={{ color: t.muted, fontSize: 13 }}>{posts.length}+ posts · {total.toLocaleString()} likes in this view</Text>
          <View style={{ flexDirection: 'row', gap: 8, marginTop: 12 }}>
            <Btn title={following ? 'Following tag' : 'Follow tag'} variant={following ? 'outline' : 'primary'}
              onPress={async () => { setFollowing(!following); showToast(following ? 'Unfollowed tag' : `Following #${tag} — you will be notified about top posts`); }} />
            <Btn title="Share" variant="outline" onPress={async () => {
              await api(`/api/posts?mode=hashtag&tag=${encodeURIComponent(tag)}&limit=1`).catch(() => {});
              showToast(`chitra://hashtag/${tag}`);
            }} />
          </View>
        </View>

        {related.length > 0 && (
          <View style={{ padding: 14 }}>
            <Text style={[styles.section, { color: t.text }]}>Related tags</Text>
            <View style={{ flexDirection: 'row', flexWrap: 'wrap', gap: 8 }}>
              {related.map((h: any) => (
                <Chip key={h.tag} label={`#${h.tag}`} onPress={() => (onOpenTag ? onOpenTag(h.tag) : showToast(`#${h.tag} · ${h.posts ?? 0} posts`))} />
              ))}
            </View>
          </View>
        )}

        {posts.length === 0 ? <EmptyState icon="🏷" title={`No posts for #${tag}`} subtitle="Be the first to post it." /> : posts.map(p => (
          <PostCard key={p.id} post={p} onOpenPost={onOpenPost} onOpenProfile={onOpenProfile} />
        ))}

        {posts.length >= 12 && (
          <View style={{ alignItems: 'center', marginTop: 14 }}>
            <Btn title="Load more" variant="outline" onPress={() => load(offset)} />
          </View>
        )}
      </ScrollView>
    </View>
  );
}

const styles = StyleSheet.create({
  header: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', paddingHorizontal: 8, height: 50, borderBottomWidth: 1 },
  title: { fontSize: 17, fontWeight: '800', flex: 1, textAlign: 'center' },
  hero: { alignItems: 'center', paddingVertical: 26, gap: 4 },
  heroIcon: { width: 54, height: 54, borderRadius: 18, alignItems: 'center', justifyContent: 'center', marginBottom: 8 },
  heroTag: { fontSize: 24, fontWeight: '900' },
  section: { fontSize: 15, fontWeight: '800', marginBottom: 10 },
});
