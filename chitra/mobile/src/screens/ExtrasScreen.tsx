import React, { useCallback, useEffect, useState } from 'react';
import { Image, Pressable, ScrollView, StyleSheet, Text, TextInput, View } from 'react-native';
import { ChevronLeft, Users, Trophy, Radio, MapPin, CalendarDays, BarChart3, Flame, Play, Bell } from 'lucide-react-native';
import { api, mediaUrl, timeAgo } from '../api';
import { useApp } from '../store';
import { useAppTheme } from '../theme';
import { Avatar, Btn, Chip, EmptyState } from '../components/ui';
import { PostCard } from '../components/PostCard';

const TABS = [
  { id: 'circles', label: 'Circles', emoji: '⭕' },
  { id: 'challenges', label: 'Challenges', emoji: '🏆' },
  { id: 'broadcasts', label: 'Broadcasts', emoji: '📣' },
  { id: 'map', label: 'Map', emoji: '🗺' },
  { id: 'insights', label: 'Insights', emoji: '📊' },
];

export function ExtrasScreen({ onBack, onOpenPost, onOpenProfile }: {
  onBack: () => void; onOpenPost: (p: any) => void; onOpenProfile: (id: string) => void;
}) {
  const t = useAppTheme();
  const { showToast } = useApp();
  const [tab, setTab] = useState('circles');
  const [circles, setCircles] = useState<any[]>([]);
  const [challenges, setChallenges] = useState<any[]>([]);
  const [broadcasts, setBroadcasts] = useState<any[]>([]);
  const [spots, setSpots] = useState<any[]>([]);
  const [insights, setInsights] = useState<any>(null);
  const [name, setName] = useState('');
  const [activeSpot, setActiveSpot] = useState<any>(null);

  const load = useCallback(async () => {
    try {
      const [c, ch, b, m] = await Promise.all([
        api('/api/circles'), api('/api/challenges'), api('/api/broadcasts'), api('/api/map'),
      ]);
      setCircles(c.circles || []); setChallenges(ch.challenges || []);
      setBroadcasts(b.broadcasts || []); setSpots(m.spots || []);
    } catch (e: any) { showToast(e.message); }
    if (tab === 'insights') { try { setInsights(await api('/api/insights/overview')); } catch {} }
  }, [tab, showToast]);
  useEffect(() => { load(); }, [load]);

  const join = async (kind: 'circles' | 'challenges' | 'broadcasts', id: string) => {
    try { await api(`/api/${kind}/${id}/join`, { method: 'POST' }).catch(async () => api(`/api/${kind}/${id}/follow`, { method: 'POST' })); showToast('Joined ✨'); load(); }
    catch (e: any) { showToast(e.message); }
  };
  const createCircle = async () => {
    if (!name.trim()) return;
    try { await api('/api/circles', { method: 'POST', body: { name: name.trim() } }); setName(''); showToast('Circle created ⭕'); load(); }
    catch (e: any) { showToast(e.message); }
  };

  return (
    <View style={{ flex: 1, backgroundColor: t.bg }}>
      <View style={[styles.header, { borderBottomColor: t.border }]}>
        <Pressable onPress={onBack} style={{ padding: 6 }}><ChevronLeft size={24} color={t.text} /></Pressable>
        <Text style={[styles.title, { color: t.text }]}>Discover more</Text>
        <View style={{ width: 34 }} />
      </View>
      <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={{ padding: 10, gap: 8, borderBottomWidth: 1, borderBottomColor: t.border }}>
        {TABS.map(tb => <Chip key={tb.id} label={tb.label} emoji={tb.emoji} active={tab === tb.id} onPress={() => setTab(tb.id)} />)}
      </ScrollView>

      {tab === 'circles' && (
        <ScrollView contentContainerStyle={{ padding: 14 }}>
          <View style={{ flexDirection: 'row', gap: 8, marginBottom: 14 }}>
            <TextInput value={name} onChangeText={setName} placeholder="New circle name" placeholderTextColor={t.muted}
              style={[styles.input, { backgroundColor: t.surface, borderColor: t.border, color: t.text, flex: 1 }]} />
            <Btn title="Create" onPress={createCircle} />
          </View>
          {circles.length === 0 && <EmptyState icon="⭕" title="No circles yet" subtitle="Groups of people who share a vibe or interest." />}
          {circles.map((c: any) => (
            <View key={c.id} style={[styles.card, { backgroundColor: t.surface, borderColor: t.border }]}>
              <View style={{ flexDirection: 'row', alignItems: 'center', gap: 10 }}>
                <View style={[styles.iconBox, { backgroundColor: t.accentSoft }]}><Users size={20} color={t.accent} /></View>
                <View style={{ flex: 1 }}>
                  <Text style={{ color: t.text, fontWeight: '800', fontSize: 15 }}>{c.name}</Text>
                  <Text style={{ color: t.muted, fontSize: 12 }}>{c.member_count ?? c.members ?? 0} members · {c.privacy || 'public'}</Text>
                </View>
                <Btn title={c.joined ? 'Joined' : 'Join'} variant={c.joined ? 'outline' : 'primary'} onPress={() => join('circles', c.id)} />
              </View>
              {!!c.members_preview && (
                <View style={{ flexDirection: 'row', marginTop: 10, gap: 4 }}>
                  {c.members_preview.slice(0, 6).map((u: any) => <Avatar key={u.id} user={u} size={26} ring={t.surface} />)}
                </View>
              )}
            </View>
          ))}
        </ScrollView>
      )}

      {tab === 'challenges' && (
        <ScrollView contentContainerStyle={{ padding: 14 }}>
          {challenges.length === 0 && <EmptyState icon="🏆" title="No active challenges" subtitle="Create one from the web dashboard or wait for the next event." />}
          {challenges.map((c: any) => (
            <View key={c.id} style={[styles.card, { backgroundColor: t.surface, borderColor: t.border }]}>
              <View style={{ flexDirection: 'row', alignItems: 'center', gap: 10 }}>
                <View style={[styles.iconBox, { backgroundColor: t.accentSoft }]}><Trophy size={20} color={t.accent2} /></View>
                <View style={{ flex: 1 }}>
                  <Text style={{ color: t.text, fontWeight: '800', fontSize: 15 }}>{c.title}</Text>
                  <Text style={{ color: t.muted, fontSize: 12 }}>{c.prompt || c.description || ''}</Text>
                </View>
              </View>
              <View style={{ flexDirection: 'row', alignItems: 'center', gap: 10, marginTop: 10 }}>
                <Flame size={14} color={t.accent} />
                <Text style={{ color: t.muted, fontSize: 12 }}>{c.participants ?? 0} participants</Text>
                <Text style={{ color: t.muted, fontSize: 12, marginLeft: 'auto' }}>ends {c.ends_at ? timeAgo(c.ends_at) : 'soon'}</Text>
                <Btn title={c.joined ? 'Joined' : 'Enter'} variant={c.joined ? 'outline' : 'primary'} onPress={() => join('challenges', c.id)} />
              </View>
            </View>
          ))}
        </ScrollView>
      )}

      {tab === 'broadcasts' && (
        <ScrollView contentContainerStyle={{ padding: 14 }}>
          {broadcasts.length === 0 && <EmptyState icon="📣" title="No channels" subtitle="Broadcast channels push one-way posts to followers." />}
          {broadcasts.map((b: any) => (
            <View key={b.id} style={[styles.card, { backgroundColor: t.surface, borderColor: t.border }]}>
              <View style={{ flexDirection: 'row', alignItems: 'center', gap: 10 }}>
                <View style={[styles.iconBox, { backgroundColor: t.accentSoft }]}><Radio size={20} color={t.accent} /></View>
                <View style={{ flex: 1 }}>
                  <Text style={{ color: t.text, fontWeight: '800', fontSize: 15 }}>{b.name}</Text>
                  <Text style={{ color: t.muted, fontSize: 12 }}>{b.subscribers ?? b.follower_count ?? 0} subscribers</Text>
                </View>
                <Btn title={b.following ? 'Following' : 'Follow'} variant={b.following ? 'outline' : 'primary'} onPress={() => join('broadcasts', b.id)} />
              </View>
              {!!b.recent_posts?.length && (
                <View style={{ marginTop: 12, gap: 8 }}>
                  {b.recent_posts.map((p: any) => (
                    <Pressable key={p.id} onPress={() => showToast(p.body || p.title)} style={{ flexDirection: 'row', gap: 8, alignItems: 'center' }}>
                      <Bell size={13} color={t.muted} />
                      <Text style={{ color: t.text, fontSize: 13, flex: 1 }} numberOfLines={2}>{p.body || p.title}</Text>
                      <Text style={{ color: t.muted, fontSize: 11 }}>{timeAgo(p.created_at)}</Text>
                    </Pressable>
                  ))}
                </View>
              )}
            </View>
          ))}
        </ScrollView>
      )}

      {tab === 'map' && (
        <ScrollView contentContainerStyle={{ padding: 14 }}>
          {activeSpot ? (
            <View>
              <Pressable onPress={() => setActiveSpot(null)} style={{ marginBottom: 10 }}>
                <Text style={{ color: t.accent, fontWeight: '700' }}>‹ All locations</Text>
              </Pressable>
              <Text style={[styles.spotTitle, { color: t.text }]}>{activeSpot.location}</Text>
              {activeSpot.posts.map((p: any) => <PostCard key={p.id} post={p} onOpenPost={onOpenPost} onOpenProfile={onOpenProfile} />)}
            </View>
          ) : (
            <>
              <Text style={{ color: t.muted, fontSize: 13, marginBottom: 12 }}>Posts from people near you — tap a place to see its feed.</Text>
              {spots.map((s: any) => (
                <Pressable key={s.location} onPress={() => setActiveSpot(s)} style={[styles.card, { backgroundColor: t.surface, borderColor: t.border }]}>
                  <View style={{ flexDirection: 'row', alignItems: 'center', gap: 10 }}>
                    <View style={[styles.iconBox, { backgroundColor: t.accentSoft }]}><MapPin size={20} color={t.accent} /></View>
                    <View style={{ flex: 1 }}>
                      <Text style={{ color: t.text, fontWeight: '800', fontSize: 15 }}>{s.location}</Text>
                      <Text style={{ color: t.muted, fontSize: 12 }}>{s.count} public posts</Text>
                    </View>
                    <Play size={16} color={t.muted} />
                  </View>
                  <View style={{ flexDirection: 'row', gap: 4, marginTop: 10 }}>
                    {s.posts.slice(0, 5).map((p: any) => (
                      <View key={p.id} style={{ width: 52, height: 52, borderRadius: 8, overflow: 'hidden', backgroundColor: t.surface2 }}>
                        {p.media?.[0] ? <Image source={{ uri: mediaUrl(p.media[0]) }} style={{ width: 52, height: 52 }} /> : <Text style={{ fontSize: 20, textAlign: 'center', marginTop: 14 }}>📝</Text>}
                      </View>
                    ))}
                  </View>
                </Pressable>
              ))}
              {spots.length === 0 && <EmptyState icon="🗺" title="No geotagged posts" />}
            </>
          )}
        </ScrollView>
      )}

      {tab === 'insights' && (
        <ScrollView contentContainerStyle={{ padding: 14 }}>
          {!insights ? <EmptyState icon="📊" title="Insights unavailable" subtitle="Open your own profile to see account analytics." /> : (
            <>
              <Text style={[styles.sectionTitle, { color: t.text }]}><BarChart3 size={17} color={t.accent} /> Last 7 days</Text>
              <View style={styles.statGrid}>
                {Object.entries(insights.totals || insights).slice(0, 8).map(([k, v]: [string, any]) => (
                  typeof v === 'number' && (
                    <View key={k} style={[styles.stat, { backgroundColor: t.surface, borderColor: t.border }]}>
                      <Text style={{ color: t.accent, fontSize: 22, fontWeight: '900' }}>{v}</Text>
                      <Text style={{ color: t.muted, fontSize: 11 }}>{k.replace(/_/g, ' ')}</Text>
                    </View>
                  )
                ))}
              </View>
              {!!insights.top_posts?.length && (
                <>
                  <Text style={[styles.sectionTitle, { color: t.text }]}>Top posts</Text>
                  {insights.top_posts.map((p: any) => (
                    <Pressable key={p.id} onPress={() => onOpenPost(p)} style={[styles.card, { backgroundColor: t.surface, borderColor: t.border }]}>
                      <Text style={{ color: t.text, fontSize: 13 }} numberOfLines={2}>{p.caption || 'Post'}</Text>
                      <Text style={{ color: t.muted, fontSize: 11, marginTop: 4 }}>{p.like_count} likes · {p.comment_count} comments</Text>
                    </Pressable>
                  ))}
                </>
              )}
              {!!insights.followers?.length && (
                <>
                  <Text style={[styles.sectionTitle, { color: t.text }]}><CalendarDays size={17} color={t.accent} /> Recent followers</Text>
                  {insights.followers.map((u: any) => (
                    <Pressable key={u.id} onPress={() => onOpenProfile(u.id)} style={styles.personRow}>
                      <Avatar user={u} size={34} />
                      <Text style={{ color: t.text, marginLeft: 10, fontWeight: '600' }}>{u.username}</Text>
                    </Pressable>
                  ))}
                </>
              )}
            </>
          )}
        </ScrollView>
      )}
    </View>
  );
}

const styles = StyleSheet.create({
  header: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', paddingHorizontal: 8, height: 50, borderBottomWidth: 1 },
  title: { fontSize: 18, fontWeight: '800' },
  input: { borderWidth: 1, borderRadius: 12, paddingHorizontal: 14, paddingVertical: 11, fontSize: 14 },
  card: { borderWidth: 1, borderRadius: 14, padding: 14, marginBottom: 10 },
  iconBox: { width: 40, height: 40, borderRadius: 12, alignItems: 'center', justifyContent: 'center' },
  spotTitle: { fontSize: 20, fontWeight: '900', marginBottom: 10 },
  sectionTitle: { fontSize: 17, fontWeight: '800', marginBottom: 10, marginTop: 6, flexDirection: 'row', alignItems: 'center', gap: 6 },
  statGrid: { flexDirection: 'row', flexWrap: 'wrap', gap: 8 },
  stat: { width: '30%', borderRadius: 12, borderWidth: 1, padding: 12, alignItems: 'center' },
  personRow: { flexDirection: 'row', alignItems: 'center', paddingVertical: 8 },
});
