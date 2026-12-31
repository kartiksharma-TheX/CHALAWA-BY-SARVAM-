import React, { useCallback, useEffect, useState } from 'react';
import { Image, Modal, Pressable, RefreshControl, ScrollView, Share, StyleSheet, Text, TextInput, View } from 'react-native';
import {
  Grid3X3, Play, Bookmark, UserCheck, Settings, Share2, QrCode, Edit3, Lock,
  BadgeCheck, MapPin, Link2, Heart, MessageCircle, ChevronLeft, MoreHorizontal, Sparkles,
} from 'lucide-react-native';
import { api, mediaUrl, timeAgo } from '../api';
import { useApp } from '../store';
import { useAppTheme } from '../theme';
import { Avatar, Btn, Chip, EmptyState, VerifiedBadge } from '../components/ui';
import { PostCard } from '../components/PostCard';

const TABS = [
  { id: 'posts', icon: '⊞', label: 'Posts' },
  { id: 'reels', icon: '▶', label: 'Reels' },
  { id: 'saved', icon: '🔖', label: 'Saved' },
  { id: 'tagged', icon: '🏷', label: 'Tagged' },
  { id: 'drafts', icon: '📝', label: 'Drafts' },
  { id: 'scheduled', icon: '⏰', label: 'Scheduled' },
  { id: 'archive', icon: '📦', label: 'Archive' },
];

export function ProfileScreen({ userId, onOpenProfile, onOpenSettings, onOpenCreate, onOpenPost }: {
  userId?: string; onOpenProfile: (id: string) => void; onOpenSettings: () => void;
  onOpenCreate: () => void; onOpenPost: (p: any) => void;
}) {
  const t = useAppTheme();
  const { user: me, showToast, refreshTick, refreshAll } = useApp();
  const own = !userId || userId === me?.id;
  const [profile, setProfile] = useState<any>(null);
  const [tab, setTab] = useState('posts');
  const [posts, setPosts] = useState<any[]>([]);
  const [edit, setEdit] = useState(false);
  const [menu, setMenu] = useState(false);
  const [qr, setQr] = useState<any>(null);
  const [form, setForm] = useState({ name: '', bio: '', website: '', location: '', pronouns: '', category: '' });
  const [refreshing, setRefreshing] = useState(false);

  const loadProfile = useCallback(async () => {
    try {
      const r = await api(`/api/users/${own ? me?.username : userId}`);
      setProfile(r);
      setForm({ name: r.name || '', bio: r.bio || '', website: r.website || '', location: r.location || '', pronouns: r.pronouns || '', category: r.category || '' });
    } catch (e: any) {
      showToast(e.message);
      setProfile(null);
    }
  }, [own, me?.username, userId, showToast]);
  useEffect(() => { loadProfile(); }, [loadProfile, refreshTick]);

  const loadPosts = useCallback(async () => {
    if (!profile) return;
    try {
      const mode = tab === 'saved' ? 'saved' : tab === 'drafts' ? 'drafts' : tab === 'scheduled' ? 'scheduled' : tab === 'archive' ? 'archive' : 'user';
      const params = new URLSearchParams({ mode, limit: '30' });
      if (mode === 'user') params.set('user_id', profile.id);
      const r = await api(`/api/posts?${params}`);
      setPosts(tab === 'reels' ? (r.posts || []).filter((p: any) => p.type === 'reel' || p.type === 'video') : r.posts || []);
    } catch {}
    setRefreshing(false);
  }, [profile, tab]);
  useEffect(() => { loadPosts(); }, [loadPosts, refreshTick]);

  const action = async (path: string, body?: any, msg = 'Done') => {
    try { const r = await api(path, { method: 'POST', body }); showToast(msg); loadProfile(); refreshAll(); return r; }
    catch (e: any) { showToast(e.message); }
  };
  const saveEdit = async () => {
    try { await api('/api/auth/me', { method: 'PATCH', body: form }); setEdit(false); loadProfile(); showToast('Profile updated ✨'); }
    catch (e: any) { showToast(e.message); }
  };
  const showQr = async () => {
    try { setQr(await api(`/api/qr/${profile.username}`)); }
    catch (e: any) { showToast(e.message); }
  };

  if (!profile) return <EmptyState icon="🔒" title="Profile unavailable" subtitle="This account may be private." />;

  return (
    <View style={{ flex: 1, backgroundColor: t.bg }}>
      <ScrollView refreshControl={<RefreshControl refreshing={refreshing} onRefresh={() => { setRefreshing(true); loadProfile(); loadPosts(); }} tintColor={t.accent} />}>
        <View style={[styles.top, { borderBottomColor: t.border }]}>
          {!own && <Pressable onPress={() => onOpenProfile(profile.id)} style={{ padding: 4 }}><ChevronLeft size={22} color={t.text} /></Pressable>}
          <Text style={[styles.username, { color: t.text }]}>{profile.username}{profile.verified && <VerifiedBadge />}</Text>
          <Pressable onPress={() => own ? setMenu(true) : setMenu(true)} style={{ padding: 6 }}><MoreHorizontal size={22} color={t.text} /></Pressable>
        </View>

        {/* Cover + avatar */}
        <View style={[styles.cover, { backgroundColor: t.accentSoft }]}>
          {!!profile.cover && <Image source={{ uri: mediaUrl(profile.cover) }} style={styles.coverImg} />}
        </View>
        <View style={styles.identity}>
          <Avatar user={profile} size={82} ring={t.bg} />
          <View style={{ flexDirection: 'row', gap: 8, marginLeft: 'auto', marginTop: 12 }}>
            {own ? <>
              <Btn title="Edit profile" variant="outline" onPress={() => setEdit(true)} />
              <Pressable onPress={onOpenSettings} style={[styles.iconBtn, { backgroundColor: t.surface }]}><Settings size={19} color={t.text} /></Pressable>
              <Pressable onPress={showQr} style={[styles.iconBtn, { backgroundColor: t.surface }]}><QrCode size={19} color={t.text} /></Pressable>
            </> : <>
              <Btn title={profile.following ? 'Following' : profile.private && !profile.following ? 'Request' : 'Follow'} variant={profile.following ? 'outline' : 'primary'}
                onPress={() => action(`/api/users/${profile.id}/follow`, undefined, profile.following ? 'Unfollowed' : 'Following ✨')} />
              <Btn title="Message" variant="outline" onPress={() => action('/api/messages/conversations', { user_id: profile.id }, 'Chat opened').then(r => r && showToast('Open Messages tab'))} />
              <Pressable onPress={() => Share.share({ message: `chitra://user/${profile.username}` })} style={[styles.iconBtn, { backgroundColor: t.surface }]}><Share2 size={18} color={t.text} /></Pressable>
            </>}
          </View>
        </View>

        <View style={{ paddingHorizontal: 16, marginTop: 6 }}>
          <View style={{ flexDirection: 'row', alignItems: 'center', gap: 6 }}>
            <Text style={[styles.name, { color: t.text }]}>{profile.name}</Text>
            {!!profile.badge && <Text style={[styles.badge, { color: t.accent2 }]}>{profile.badge}</Text>}
          </View>
          <Text style={{ color: t.muted, fontSize: 13 }}>@{profile.username} · {profile.category || 'Member'}</Text>
          {!!profile.bio && <Text style={{ color: t.text, fontSize: 14, lineHeight: 20, marginTop: 8 }}>{profile.bio}</Text>}
          {!!profile.status_text && <Text style={{ color: t.accent, fontSize: 12, marginTop: 6 }}>💬 {profile.status_text}</Text>}
          <View style={{ flexDirection: 'row', flexWrap: 'wrap', gap: 12, marginTop: 8 }}>
            {!!profile.location && <Text style={{ color: t.muted, fontSize: 12 }}><MapPin size={12} color={t.muted} /> {profile.location}</Text>}
            {!!profile.website && <Text style={{ color: t.accent, fontSize: 12 }}><Link2 size={12} color={t.accent} /> {profile.website}</Text>}
          </View>
          {!!profile.pronouns && <Text style={{ color: t.muted, fontSize: 12, marginTop: 4 }}>{profile.pronouns}</Text>}
          {!!profile.streak && <Text style={{ color: t.accent2, fontSize: 12, marginTop: 6 }}>🔥 {profile.streak}-day streak</Text>}
          {!!profile.link_in_bio?.length && profile.link_in_bio.map((l: any, i: number) => (
            <Pressable key={i} onPress={() => showToast(l.url)} style={[styles.linkChip, { backgroundColor: t.surface }]}>
              <Text style={{ color: t.accent, fontWeight: '600', fontSize: 12 }}>🔗 {l.title}</Text>
            </Pressable>
          ))}
          <View style={{ flexDirection: 'row', gap: 20, marginTop: 14, marginBottom: 10 }}>
            <Stat n={profile.counts.posts} label="posts" />
            <Stat n={profile.counts.followers} label="followers" onPress={() => showToast(`${profile.counts.followers} followers`)} />
            <Stat n={profile.counts.following} label="following" />
          </View>
          {profile.follower && !profile.following && <Text style={{ color: t.muted, fontSize: 12 }}>Follows you</Text>}
        </View>

        {/* Story highlights */}
        {!!profile.highlights?.length && (
          <ScrollView horizontal contentContainerStyle={{ padding: 14, gap: 14 }} showsHorizontalScrollIndicator={false}>
            {profile.highlights.map((h: any) => (
              <Pressable key={h.id} onPress={() => showToast(`Highlight: ${h.title}`)} style={{ alignItems: 'center', width: 64 }}>
                <View style={[styles.highlight, { borderColor: t.border }]}>
                  {h.cover ? <Image source={{ uri: mediaUrl(h.cover) }} style={{ width: 56, height: 56, borderRadius: 28 }} /> : <Text style={{ fontSize: 22 }}>✨</Text>}
                </View>
                <Text numberOfLines={1} style={{ color: t.text, fontSize: 11, marginTop: 4 }}>{h.title}</Text>
              </Pressable>
            ))}
          </ScrollView>
        )}

        {/* Tabs */}
        <View style={{ borderTopWidth: 1, borderTopColor: t.border, borderBottomWidth: 1, borderBottomColor: t.border }}>
          <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={{ paddingHorizontal: 6 }}>
            {(own ? TABS : TABS.slice(0, 2)).map((tb) => (
              <Pressable key={tb.id} onPress={() => setTab(tb.id)} style={[styles.tab, tab === tb.id && { borderBottomWidth: 2, borderBottomColor: t.accent }]}>
                <Text style={{ color: tab === tb.id ? t.accent : t.muted, fontSize: 16 }}>{tb.icon}</Text>
                <Text style={{ color: tab === tb.id ? t.text : t.muted, fontSize: 11, fontWeight: '600' }}>{tb.label}</Text>
              </Pressable>
            ))}
          </ScrollView>
        </View>

        {tab === 'posts' || tab === 'reels' || tab === 'saved' || tab === 'drafts' || tab === 'scheduled' || tab === 'archive' ? (
          <View>
            {posts.length === 0 ? <EmptyState icon="📭" title={`No ${tab} yet`} subtitle={own ? 'Tap + to share something.' : undefined} action={own ? <Btn title="Create post" onPress={onOpenCreate} /> : undefined} />
              : posts.map(p => <PostCard key={p.id} post={p} onOpenProfile={onOpenProfile} onOpenPost={onOpenPost} />)}
          </View>
        ) : <EmptyState icon="🏷" title="No tagged posts" />}
      </ScrollView>

      {/* Profile menu */}
      <Modal visible={menu} transparent animationType="fade" onRequestClose={() => setMenu(false)}>
        <Pressable style={{ flex: 1, backgroundColor: 'rgba(0,0,0,0.45)', justifyContent: 'flex-end' }} onPress={() => setMenu(false)}>
          <View style={[styles.sheet, { backgroundColor: t.surface }]}>
            {own ? <>
              <MenuAction label="Settings & privacy" onPress={() => { setMenu(false); onOpenSettings(); }} />
              <MenuAction label="QR code / friend code" onPress={() => { setMenu(false); showQr(); }} />
              <MenuAction label="Share profile" onPress={() => { setMenu(false); Share.share({ message: `chitra://user/${profile.username}` }); }} />
              <MenuAction label="Data export" onPress={() => { setMenu(false); api('/api/settings/export').then(r => showToast(`Exported ${r.posts?.length || 0} posts`)).catch(() => {}); }} />
            </> : <>
              <MenuAction label={profile.close_friend ? 'Remove from Close Friends' : 'Add to Close Friends'} onPress={() => { setMenu(false); action(`/api/users/${profile.id}/close-friend`); }} />
              <MenuAction label={profile.muting ? 'Unmute' : 'Mute'} onPress={() => { setMenu(false); action(`/api/users/${profile.id}/mute`); }} />
              <MenuAction label={profile.restricted ? 'Unrestrict' : 'Restrict'} onPress={() => { setMenu(false); action(`/api/users/${profile.id}/restrict`); }} />
              <MenuAction label={profile.blocked ? 'Unblock' : 'Block'} warning onPress={() => { setMenu(false); api(`/api/users/${profile.id}/block`, { method: profile.blocked ? 'DELETE' : 'POST' }).then(() => { loadProfile(); showToast(profile.blocked ? 'Unblocked' : 'Blocked'); }).catch(e => showToast(e.message)); }} />
              <MenuAction label="Report account" warning onPress={() => { setMenu(false); action(`/api/users/${profile.id}/report`, { reason: 'spam' }, 'Reported'); }} />
            </>}
            <Btn title="Cancel" variant="ghost" onPress={() => setMenu(false)} />
          </View>
        </Pressable>
      </Modal>

      {/* Edit profile */}
      <Modal visible={edit} animationType="slide" onRequestClose={() => setEdit(false)}>
        <View style={[styles.modal, { backgroundColor: t.bg }]}>
          <View style={[styles.top, { borderBottomColor: t.border }]}>
            <Pressable onPress={() => setEdit(false)}><ChevronLeft size={22} color={t.text} /></Pressable>
            <Text style={[styles.username, { color: t.text }]}>Edit profile</Text>
            <Btn title="Save" onPress={saveEdit} />
          </View>
          <ScrollView style={{ padding: 14 }}>
            {(['name', 'bio', 'website', 'location', 'pronouns', 'category'] as const).map(k => (
              <View key={k} style={{ marginBottom: 12 }}>
                <Text style={{ color: t.muted, fontSize: 12, marginBottom: 4, textTransform: 'capitalize' }}>{k}</Text>
                <TextInput value={form[k]} onChangeText={v => setForm({ ...form, [k]: v })} multiline={k === 'bio'}
                  placeholderTextColor={t.muted} style={{ backgroundColor: t.surface, borderColor: t.border, borderWidth: 1, borderRadius: 10, padding: 12, color: t.text, minHeight: k === 'bio' ? 80 : 44 }} />
              </View>
            ))}
          </ScrollView>
        </View>
      </Modal>

      {/* QR code */}
      <Modal visible={!!qr} transparent animationType="fade" onRequestClose={() => setQr(null)}>
        <Pressable style={[styles.qrOverlay]} onPress={() => setQr(null)}>
          <View style={[styles.qrCard, { backgroundColor: t.surface }]}>
            <Text style={[styles.name, { color: t.text }]}>Scan or share</Text>
            <View style={[styles.qrBox, { backgroundColor: t.accentSoft }]}>
              <QrCode size={110} color={t.accent} />
            </View>
            <Text style={{ color: t.text, fontWeight: '800', letterSpacing: 2 }}>{qr?.code}</Text>
            <Text style={{ color: t.muted, fontSize: 12, marginTop: 6 }}>{qr?.uri}</Text>
            <Btn title="Copy code" variant="outline" style={{ marginTop: 14 }} onPress={() => showToast('Friend code copied')} />
          </View>
        </Pressable>
      </Modal>
    </View>
  );
}

function Stat({ n, label, onPress }: { n: number; label: string; onPress?: () => void }) {
  return (
    <Pressable onPress={onPress} style={{ alignItems: 'center' }}>
      <Text style={{ fontWeight: '800', fontSize: 16, color: useAppTheme().text }}>{n}</Text>
      <Text style={{ fontSize: 12, color: useAppTheme().muted }}>{label}</Text>
    </Pressable>
  );
}
function MenuAction({ label, warning, onPress }: { label: string; warning?: boolean; onPress: () => void }) {
  const t = useAppTheme();
  return <Pressable onPress={onPress} style={{ paddingVertical: 14, paddingHorizontal: 20 }}><Text style={{ color: warning ? t.danger : t.text, fontSize: 15, fontWeight: '600' }}>{label}</Text></Pressable>;
}

const styles = StyleSheet.create({
  top: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', paddingHorizontal: 12, height: 48, borderBottomWidth: 1 },
  username: { fontSize: 18, fontWeight: '800' },
  cover: { height: 110 },
  coverImg: { width: '100%', height: '100%' },
  identity: { flexDirection: 'row', paddingHorizontal: 16, marginTop: -38 },
  iconBtn: { width: 44, height: 44, borderRadius: 12, alignItems: 'center', justifyContent: 'center' },
  name: { fontSize: 19, fontWeight: '800' },
  badge: { fontSize: 11, fontWeight: '700', paddingHorizontal: 7, paddingVertical: 2, borderRadius: 8, backgroundColor: 'rgba(124,58,237,0.12)', overflow: 'hidden' },
  linkChip: { alignSelf: 'flex-start', paddingHorizontal: 10, paddingVertical: 5, borderRadius: 8, marginTop: 6 },
  highlight: { width: 60, height: 60, borderRadius: 30, borderWidth: 2, alignItems: 'center', justifyContent: 'center' },
  tab: { width: 88, alignItems: 'center', paddingVertical: 10, gap: 3 },
  sheet: { borderTopLeftRadius: 20, borderTopRightRadius: 20, paddingBottom: 28 },
  modal: { flex: 1 },
  qrOverlay: { flex: 1, backgroundColor: 'rgba(0,0,0,0.6)', alignItems: 'center', justifyContent: 'center', padding: 24 },
  qrCard: { borderRadius: 20, padding: 24, alignItems: 'center', width: '100%' },
  qrBox: { padding: 20, borderRadius: 16, marginVertical: 16 },
});
