import React, { useState } from 'react';
import { Image, Modal, Pressable, ScrollView, StyleSheet, Text, TextInput, View } from 'react-native';
import { X, Heart, Send, Plus } from 'lucide-react-native';
import { api, mediaUrl } from '../api';
import { useApp } from '../store';
import { useAppTheme } from '../theme';
import { Avatar } from './ui';
import type { StoryGroup } from '../types';

export function StoryBar({ groups, onRefresh, onCreate, onOpenProfile }: {
  groups: StoryGroup[]; onRefresh: () => void; onCreate: () => void; onOpenProfile: (id: string) => void;
}) {
  const t = useAppTheme();
  const { showToast } = useApp();
  const [viewing, setViewing] = useState<StoryGroup | null>(null);
  const [index, setIndex] = useState(0);
  const [reply, setReply] = useState('');
  const [viewers, setViewers] = useState<any[]>([]);

  const open = (g: StoryGroup) => {
    setViewing(g); setIndex(0); setReply('');
    const s = g.stories[0];
    if (s) api(`/api/stories/${s.id}/view`, { method: 'POST' }).then(r => setViewers(r.viewers || [])).catch(() => {});
  };
  const next = () => {
    if (!viewing) return;
    if (index + 1 < viewing.stories.length) {
      const ni = index + 1;
      setIndex(ni);
      api(`/api/stories/${viewing.stories[ni].id}/view`, { method: 'POST' }).then(r => setViewers(r.viewers || [])).catch(() => {});
    } else { setViewing(null); onRefresh(); }
  };
  const voteSticker = async (si: number, opt: number) => {
    if (!viewing) return;
    try { await api(`/api/stories/${viewing.stories[index].id}/sticker/${si}/vote`, { method: 'POST', body: { option: opt } }); showToast('Voted 🗳️'); }
    catch (e: any) { showToast(e.message); }
  };
  const sendReply = async () => {
    if (!viewing || !reply.trim()) return;
    try {
      await api(`/api/stories/${viewing.stories[index].id}/view`, { method: 'POST', body: { reply_text: reply.trim() } });
      showToast('Reply sent 💬'); setReply(''); setViewers([]);
    } catch (e: any) { showToast(e.message); }
  };
  const story = viewing?.stories[index];

  return (
    <>
      <ScrollView horizontal showsHorizontalScrollIndicator={false} style={[styles.bar, { borderBottomColor: t.border }]} contentContainerStyle={{ paddingHorizontal: 10, gap: 12, alignItems: 'center' }}>
        <Pressable onPress={onCreate} style={{ alignItems: 'center', width: 64 }}>
          <View style={[styles.addRing, { borderColor: t.border }]}>
            <Plus size={22} color={t.accent} />
          </View>
          <Text style={[styles.name, { color: t.muted }]}>Your story</Text>
        </Pressable>
        {groups.map(g => (
          <Pressable key={g.user.id} onPress={() => open(g)} style={{ alignItems: 'center', width: 66 }}>
            <Avatar user={g.user} size={54} ring={g.seen ? t.border : t.accent} />
            <Text numberOfLines={1} style={[styles.name, { color: t.text }]}>{g.user.username}</Text>
          </Pressable>
        ))}
      </ScrollView>

      <Modal visible={!!viewing} animationType="fade" onRequestClose={() => { setViewing(null); onRefresh(); }}>
        {viewing && story && (
          <View style={styles.viewerBg}>
            <Pressable style={StyleSheet.absoluteFill} onPress={next} />
            {!!story.media ? (
              <Image source={{ uri: mediaUrl(story.media) }} style={StyleSheet.absoluteFill} resizeMode="cover" />
            ) : (
              <View style={[StyleSheet.absoluteFill, { backgroundColor: story.background || '#7C3AED' }]} />
            )}
            <View style={styles.viewerTop}>
              <Pressable onPress={() => { setViewing(null); onRefresh(); }} style={{ padding: 6 }}><X size={24} color="#FFF" /></Pressable>
              <Pressable style={{ flexDirection: 'row', alignItems: 'center', gap: 8 }} onPress={() => { setViewing(null); onOpenProfile(viewing.user.id); }}>
                <Avatar user={viewing.user} size={32} />
                <Text style={{ color: '#FFF', fontWeight: '700' }}>{viewing.user.username}</Text>
              </Pressable>
              <Text style={{ color: '#FFF', fontSize: 12 }}>{index + 1}/{viewing.stories.length}</Text>
            </View>
            <View style={styles.progressRow}>
              {viewing.stories.map((_, i) => <View key={i} style={[styles.progress, { backgroundColor: i <= index ? '#FFF' : 'rgba(255,255,255,0.35)' }]} />)}
            </View>
            {!!story.caption && <Text style={styles.storyCaption}>{story.caption}</Text>}
            {(story.stickers || []).map((s: any, si: number) => (
              <View key={si} style={styles.sticker}>
                <Text style={{ color: '#FFF', fontWeight: '700', fontSize: 14 }}>{s.question || s.emoji || 'Sticker'}</Text>
                {(s.options || []).map((o: any, oi: number) => (
                  <Pressable key={oi} onPress={() => voteSticker(si, oi)} style={styles.stickerOpt}>
                    <Text style={{ color: '#FFF', fontSize: 13 }}>{o.text} {s.voted_option !== undefined ? `— ${o.votes || 0}` : ''}</Text>
                  </Pressable>
                ))}
              </View>
            ))}
            <View style={styles.viewerBottom}>
              <Text style={{ color: 'rgba(255,255,255,0.85)', fontSize: 11 }}>{story.views_count} views {viewers.length ? `· ${viewers.slice(0, 3).map(v => v.username).join(', ')}` : ''}</Text>
              <View style={{ flexDirection: 'row', alignItems: 'center', gap: 8 }}>
                <Pressable onPress={next}><Heart size={22} color="#FFF" /></Pressable>
                <TextInput value={reply} onChangeText={setReply} placeholder="Reply to story…" placeholderTextColor="rgba(255,255,255,0.75)"
                  style={styles.replyInput} onSubmitEditing={sendReply} />
                <Pressable onPress={sendReply}><Send size={20} color="#FFF" /></Pressable>
              </View>
            </View>
          </View>
        )}
      </Modal>
    </>
  );
}

const styles = StyleSheet.create({
  bar: { paddingVertical: 8, borderBottomWidth: 1 },
  addRing: { width: 58, height: 58, borderRadius: 29, borderWidth: 1.5, borderStyle: 'dashed', alignItems: 'center', justifyContent: 'center' },
  name: { fontSize: 11, marginTop: 4, fontWeight: '600', maxWidth: 66, textAlign: 'center' },
  viewerBg: { flex: 1, backgroundColor: '#000', justifyContent: 'space-between' },
  viewerTop: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', padding: 14, paddingTop: 40 },
  progressRow: { position: 'absolute', top: 34, left: 12, right: 12, flexDirection: 'row', gap: 3 },
  progress: { flex: 1, height: 2.5, borderRadius: 2 },
  storyCaption: { color: '#FFF', fontSize: 16, fontWeight: '600', textAlign: 'center', marginBottom: 20, textShadowColor: '#000', textShadowRadius: 4 },
  sticker: { alignSelf: 'center', backgroundColor: 'rgba(0,0,0,0.45)', borderRadius: 12, padding: 12, gap: 6, marginBottom: 30 },
  stickerOpt: { borderWidth: 1, borderColor: 'rgba(255,255,255,0.6)', borderRadius: 8, paddingHorizontal: 12, paddingVertical: 6 },
  viewerBottom: { padding: 16, paddingBottom: 36, gap: 10 },
  replyInput: { flex: 1, borderWidth: 1, borderColor: 'rgba(255,255,255,0.6)', borderRadius: 20, paddingHorizontal: 14, paddingVertical: 8, color: '#FFF', fontSize: 14 },
});
