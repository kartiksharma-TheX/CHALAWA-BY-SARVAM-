import React, { useEffect, useState } from 'react';
import { Alert, Image, Pressable, ScrollView, StyleSheet, Switch, Text, TextInput, View } from 'react-native';
import * as ImagePicker from 'expo-image-picker';
import * as FileSystem from 'expo-file-system';
import { Camera, Image as ImageIcon, Send, Clock, Save, BarChart3, Sparkles, MapPin, X } from 'lucide-react-native';
import { api } from '../api';
import { useApp } from '../store';
import { useAppTheme } from '../theme';
import { Btn, Chip } from '../components/ui';

const MOODS = ['happy', 'chill', 'dreamy', 'bold', 'cozy', 'moody', 'grateful', 'adventurous', 'focused'];
const FILTERS = ['', 'warm', 'film', 'neon', 'b&w', 'vintage'];
const BACKGROUNDS = ['#7C3AED', '#EC4899', '#0EA5E9', '#F97316', '#10B981', '#111827'];

export function CreateScreen({ initial, onDone }: { initial?: any; onDone: () => void }) {
  const t = useAppTheme();
  const { showToast, haptic } = useApp();
  const [kind, setKind] = useState<'post' | 'story' | 'reel'>(initial?.type === 'reel' ? 'reel' : 'post');
  const [media, setMedia] = useState<string[]>([]);
  const [caption, setCaption] = useState('');
  const [location, setLocation] = useState('');
  const [mood, setMood] = useState('');
  const [filter, setFilter] = useState('');
  const [altText, setAltText] = useState('');
  const [sound, setSound] = useState(initial?.sound || '');
  const [isPoll, setIsPoll] = useState(false);
  const [pollOptions, setPollOptions] = useState(['', '']);
  const [closeFriends, setCloseFriends] = useState(false);
  const [scheduleAt, setScheduleAt] = useState('');
  const [asDraft, setAsDraft] = useState(false);
  const [bg, setBg] = useState(BACKGROUNDS[0]);
  const [busy, setBusy] = useState(false);
  const [drafts, setDrafts] = useState<any[]>([]);

  useEffect(() => { api('/api/posts?mode=drafts').then(r => setDrafts(r.posts || [])).catch(() => {}); }, []);

  const pick = async (camera: boolean) => {
    const perm = camera ? await ImagePicker.requestCameraPermissionsAsync() : await ImagePicker.requestMediaLibraryPermissionsAsync();
    if (!perm.granted) { showToast('Media permission needed'); return; }
    const res = camera
      ? await ImagePicker.launchCameraAsync({ allowsEditing: true, quality: 0.85, mediaTypes: ['images', 'videos'] })
      : await ImagePicker.launchImageLibraryAsync({ allowsMultipleSelection: kind !== 'story', quality: 0.85, mediaTypes: ['images', 'videos'] });
    if (!res.canceled) setMedia(res.assets.map(a => a.uri));
  };

  const submit = async () => {
    if (busy) return;
    if (kind !== 'story' && !media.length && !caption.trim() && !isPoll) { showToast('Add a photo, video or caption'); return; }
    setBusy(true);
    try {
      if (kind === 'story') {
        const stickers: any[] = [];
        if (isPoll && pollOptions.some(o => o.trim())) {
          stickers.push({ type: 'poll', question: caption || 'Your take?', options: pollOptions.filter(o => o.trim()).map(o => ({ text: o, votes: 0 })) });
        }
        let storyMedia = '';
        if (media[0]) {
          const b64 = await FileSystem.readAsStringAsync(media[0], { encoding: 'base64' });
          const ext = media[0].split('.').pop()?.toLowerCase() || 'jpg';
          storyMedia = `data:${ext === 'png' ? 'image/png' : 'image/jpeg'};base64,${b64}`;
        }
        await api('/api/stories', { method: 'POST', body: { media: storyMedia, caption, background: bg, stickers, close_friends_only: closeFriends } });
        showToast('Story shared ✨');
      } else {
        const body: any = {
          type: isPoll ? 'poll' : kind === 'reel' || media.some(m => m.endsWith('.mp4')) ? 'reel' : media.length > 1 ? 'carousel' : media.length ? 'image' : 'text',
          caption, location, mood, filter, alt_text: altText, sound,
          allow_empty: true, is_draft: asDraft, scheduled_at: scheduleAt || null,
          poll: isPoll ? { question: caption || 'Pick one', options: pollOptions.filter(o => o.trim()) } : undefined,
          reel_meta: kind === 'reel' ? { duration: 15, speed: 1, remix_of: initial?.remixOf } : undefined,
        };
        if (media.length === 1) {
          const b64 = await FileSystem.readAsStringAsync(media[0], { encoding: 'base64' });
          const ext = media[0].split('.').pop()?.toLowerCase() || 'jpg';
          const mime = ext === 'png' ? 'image/png' : ext === 'mp4' ? 'video/mp4' : 'image/jpeg';
          body.media = [`data:${mime};base64,${b64}`];
        }
        await api('/api/posts', { method: 'POST', body });
        showToast(asDraft ? 'Draft saved 📝' : scheduleAt ? 'Post scheduled ⏰' : 'Shared to Chitra 🎉');
      }
      haptic();
      onDone();
    } catch (e: any) { showToast(e.message); }
    finally { setBusy(false); }
  };

  const input = (placeholder: string, value: string, onChange: (s: string) => void, multiline = false) => (
    <TextInput value={value} onChangeText={onChange} placeholder={placeholder} placeholderTextColor={t.muted}
      multiline={multiline} style={[styles.input, { backgroundColor: t.surface, borderColor: t.border, color: t.text, minHeight: multiline ? 84 : 44 }]} />
  );

  return (
    <ScrollView style={{ flex: 1, backgroundColor: t.bg }} contentContainerStyle={{ padding: 14, paddingBottom: 60 }}>
      <View style={{ flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center', marginBottom: 12 }}>
        <Text style={[styles.title, { color: t.text }]}>Create</Text>
        <Pressable onPress={onDone}><X size={22} color={t.text} /></Pressable>
      </View>
      <View style={{ flexDirection: 'row', gap: 8, marginBottom: 14 }}>
        <Chip label="Post" emoji="📷" active={kind === 'post'} onPress={() => setKind('post')} />
        <Chip label="Story" emoji="✨" active={kind === 'story'} onPress={() => setKind('story')} />
        <Chip label="Reel" emoji="🎬" active={kind === 'reel'} onPress={() => setKind('reel')} />
      </View>

      {media.length > 0 ? (
        <View style={styles.previewWrap}>
          {media.map((uri, i) => <Image key={i} source={{ uri }} style={styles.preview} />)}
          <Pressable onPress={() => setMedia([])} style={styles.removeMedia}><X size={16} color="#FFF" /></Pressable>
        </View>
      ) : (
        <View style={[styles.pickerBox, { backgroundColor: kind === 'story' ? bg : t.surface, borderColor: t.border }]}>
          <Text style={{ fontSize: 32 }}>{kind === 'story' ? '✨' : kind === 'reel' ? '🎬' : '📷'}</Text>
          <Text style={{ color: kind === 'story' ? '#FFF' : t.muted, fontSize: 13, marginVertical: 6 }}>
            {kind === 'story' ? 'Share a moment that disappears in 24h' : 'Drop a photo, video, or just words'}
          </Text>
          <View style={{ flexDirection: 'row', gap: 8 }}>
            <Btn title="Gallery" variant="outline" onPress={() => pick(false)} />
            <Btn title="Camera" variant="outline" onPress={() => pick(true)} />
          </View>
          {kind === 'story' && (
            <View style={{ flexDirection: 'row', gap: 8, marginTop: 12 }}>
              {BACKGROUNDS.map(c => <Pressable key={c} onPress={() => setBg(c)} style={{ width: 24, height: 24, borderRadius: 12, backgroundColor: c, borderWidth: bg === c ? 3 : 0, borderColor: '#FFF' }} />)}
            </View>
          )}
        </View>
      )}

      {input(kind === 'story' ? 'Story caption or question…' : 'Write a caption… #hashtags #mood', caption, setCaption, true)}

      {kind !== 'story' && <>
        <View style={styles.space} />
        {input('Location (e.g. Chandigarh, India)', location, setLocation)}
        <View style={styles.space} />
        {input('Alt text for accessibility (optional)', altText, setAltText)}
        {kind === 'reel' && <><View style={styles.space} />{input('Audio track / sound', sound, setSound)}</>}

        <Text style={[styles.label, { color: t.text }]}>Mood tag</Text>
        <ScrollView horizontal contentContainerStyle={{ gap: 8, paddingBottom: 4 }}>
          {MOODS.map(m => <Chip key={m} label={m} emoji="✨" active={mood === m} onPress={() => setMood(mood === m ? '' : m)} />)}
        </ScrollView>
        <Text style={[styles.label, { color: t.text }]}>Filter</Text>
        <ScrollView horizontal contentContainerStyle={{ gap: 8, paddingBottom: 4 }}>
          {FILTERS.map(f => <Chip key={f || 'none'} label={f || 'None'} active={filter === f} onPress={() => setFilter(f)} />)}
        </ScrollView>
      </>}

      <Pressable onPress={() => setIsPoll(!isPoll)} style={styles.toggleRow}>
        <BarChart3 size={18} color={t.accent} />
        <Text style={{ color: t.text, fontWeight: '600', marginLeft: 8 }}>{isPoll ? 'Remove poll / sticker' : kind === 'story' ? 'Add poll sticker' : 'Make a poll post'}</Text>
        <Switch value={isPoll} onValueChange={setIsPoll} />
      </Pressable>
      {isPoll && (
        <View style={{ gap: 8 }}>
          {pollOptions.map((o, i) => (
            <TextInput key={i} value={o} onChangeText={v => setPollOptions(prev => prev.map((x, j) => j === i ? v : x))}
              placeholder={`Option ${i + 1}`} placeholderTextColor={t.muted}
              style={[styles.input, { backgroundColor: t.surface, borderColor: t.border, color: t.text }]} />
          ))}
          {pollOptions.length < 4 && <Btn title="+ Add option" variant="ghost" onPress={() => setPollOptions([...pollOptions, ''])} />}
        </View>
      )}

      {kind === 'story' ? (
        <Pressable onPress={() => setCloseFriends(!closeFriends)} style={styles.toggleRow}>
          <Sparkles size={18} color={t.accent2} />
          <Text style={{ color: t.text, fontWeight: '600', marginLeft: 8 }}>Close friends only</Text>
          <Switch value={closeFriends} onValueChange={setCloseFriends} />
        </Pressable>
      ) : (
        <>
          <Pressable onPress={() => setAsDraft(!asDraft)} style={styles.toggleRow}>
            <Save size={18} color={t.muted} />
            <Text style={{ color: t.text, fontWeight: '600', marginLeft: 8 }}>Save as draft</Text>
            <Switch value={asDraft} onValueChange={setAsDraft} />
          </Pressable>
          <Text style={[styles.label, { color: t.text }]}><Clock size={14} color={t.muted} /> Schedule for (ISO date, optional)</Text>
          {input('2026-12-31T18:00:00.000Z', scheduleAt, setScheduleAt)}
          {drafts.length > 0 && (
            <View style={{ marginTop: 10 }}>
              <Text style={[styles.label, { color: t.text }]}>Your drafts ({drafts.length})</Text>
              {drafts.map(d => (
                <Pressable key={d.id} onPress={() => { setCaption(d.caption || ''); setLocation(d.location || ''); setMood(d.mood || ''); showToast('Draft loaded'); }} style={[styles.draftRow, { backgroundColor: t.surface }]}>
                  <Text style={{ color: t.text }} numberOfLines={1}>{d.caption || 'Untitled draft'}</Text>
                </Pressable>
              ))}
            </View>
          )}
        </>
      )}

      <Btn title={busy ? 'Sharing…' : kind === 'story' ? 'Share story' : asDraft ? 'Save draft' : 'Share now'} onPress={submit} loading={busy} style={{ marginTop: 18 }} />
      {initial?.remixOf && <Text style={{ color: t.accent, textAlign: 'center', marginTop: 8, fontSize: 12 }}>Remixing reel {initial.remixOf.slice(0, 12)}…</Text>}
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  title: { fontSize: 26, fontWeight: '900' },
  pickerBox: { borderWidth: 1.5, borderStyle: 'dashed', borderRadius: 16, padding: 24, alignItems: 'center', marginBottom: 12 },
  previewWrap: { borderRadius: 14, overflow: 'hidden', marginBottom: 12, position: 'relative' },
  preview: { width: '100%', height: 260, resizeMode: 'cover', marginBottom: 2 },
  removeMedia: { position: 'absolute', top: 10, right: 10, backgroundColor: 'rgba(0,0,0,0.6)', borderRadius: 14, padding: 6 },
  input: { borderWidth: 1, borderRadius: 12, paddingHorizontal: 14, paddingVertical: 11, fontSize: 14, textAlignVertical: 'top' },
  space: { height: 10 },
  label: { fontSize: 13, fontWeight: '700', marginTop: 14, marginBottom: 8, flexDirection: 'row', alignItems: 'center', gap: 6 },
  toggleRow: { flexDirection: 'row', alignItems: 'center', paddingVertical: 10, gap: 4 },
  draftRow: { padding: 12, borderRadius: 10, marginBottom: 6 },
});
