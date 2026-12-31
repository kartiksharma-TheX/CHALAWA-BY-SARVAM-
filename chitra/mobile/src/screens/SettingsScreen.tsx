import React, { useEffect, useState } from 'react';
import { Alert, ScrollView, StyleSheet, Text, TextInput, View } from 'react-native';
import { ChevronLeft } from 'lucide-react-native';
import { api, getApiUrl, setApiUrl } from '../api';
import { useApp } from '../store';
import { ACCENTS, useAppTheme } from '../theme';
import { Btn, Chip, Row, Switch } from '../components/ui';

const WHO = ['everyone', 'followers', 'close_friends', 'nobody'];
const LANGS: [string, string][] = [['en', 'English'], ['hi', 'हिन्दी'], ['pa', 'ਪੰਜਾਬੀ'], ['es', 'Español'], ['fr', 'Français'], ['ar', 'العربية']];
const SENSITIVE = ['blur', 'hide', 'show'];

export function SettingsScreen({ onBack }: { onBack: () => void }) {
  const t = useAppTheme();
  const { settings, updateSettings, logout, showToast, user, refreshMe } = useApp();
  const [tab, setTab] = useState<'general' | 'privacy' | 'notifications' | 'account' | 'server'>('general');
  const [privacy, setPrivacy] = useState<any>(null);
  const [server, setServer] = useState(getApiUrl());
  const [filterText, setFilterText] = useState((settings.keyword_filters || []).join(', '));
  const [currentPw, setCurrentPw] = useState('');
  const [newPw, setNewPw] = useState('');
  const [twoFaCode, setTwoFaCode] = useState('');
  const [twoFaSecret, setTwoFaSecret] = useState('');
  const [status, setStatus] = useState('');

  useEffect(() => { api('/api/settings/privacy').then(r => setPrivacy(r.privacy || r)).catch(() => {}); }, []);

  const set = (patch: any) => updateSettings(patch);
  const doChange = async () => {
    if (newPw.length < 8) { showToast('Password must be at least 8 characters'); return; }
    try { await api('/api/auth/password', { method: 'POST', body: { current_password: currentPw, new_password: newPw } }); showToast('Password changed 🔒'); setCurrentPw(''); setNewPw(''); }
    catch (e: any) { showToast(e.message); }
  };
  const setup2fa = async () => {
    try { const r = await api('/api/auth/2fa/setup', { method: 'POST' }); setTwoFaSecret(r.secret || r.totp_secret || ''); showToast('Add this secret to your authenticator app'); }
    catch (e: any) { showToast(e.message); }
  };
  const enable2fa = async () => {
    try { await api('/api/auth/2fa/enable', { method: 'POST', body: { code: twoFaCode } }); showToast('Two-factor enabled 🔐'); refreshMe(); }
    catch (e: any) { showToast(e.message); }
  };
  const deactivate = () => Alert.alert('Deactivate account?', 'Your profile will be hidden until you log in again.', [
    { text: 'Cancel', style: 'cancel' },
    { text: 'Deactivate', style: 'destructive', onPress: async () => { await api('/api/auth/deactivate', { method: 'POST' }).catch(() => {}); await logout(); } },
  ]);

  const TABS = [['general', 'General'], ['privacy', 'Privacy'], ['notifications', 'Alerts'], ['account', 'Account'], ['server', 'Server']] as const;

  return (
    <View style={{ flex: 1, backgroundColor: t.bg }}>
      <View style={[styles.header, { borderBottomColor: t.border }]}>
        <ChevronLeft size={24} color={t.text} onPress={onBack} />
        <Text style={[styles.title, { color: t.text }]}>Settings</Text>
        <View style={{ width: 24 }} />
      </View>
      <View style={{ flexDirection: 'row', paddingHorizontal: 8, paddingVertical: 8, gap: 8, flexWrap: 'wrap', borderBottomWidth: 1, borderBottomColor: t.border }}>
        {TABS.map(([id, label]) => <Chip key={id} label={label} active={tab === id} onPress={() => setTab(id)} />)}
      </View>

      <ScrollView contentContainerStyle={{ padding: 14, paddingBottom: 60 }}>
        {tab === 'general' && <>
          <Label>Appearance</Label>
          <Section>
            <Row label="Theme" value={settings.theme} right={<View style={{ flexDirection: 'row', gap: 6 }}>
              {(['system', 'light', 'dark'] as const).map(v => <Chip key={v} label={v} active={settings.theme === v} onPress={() => set({ theme: v })} />)}
            </View>} />
            <Label>Accent colour</Label>
            <View style={{ flexDirection: 'row', gap: 10, paddingHorizontal: 16, marginBottom: 14, flexWrap: 'wrap' }}>
              {Object.entries(ACCENTS).map(([name, c]) => (
                <Chip key={name} label={name} emoji="●" active={settings.accent === name} onPress={() => set({ accent: name })} />
              ))}
            </View>
            <Row label="Font size" value={`${settings.font_scale}`} right={<View style={{ flexDirection: 'row', gap: 6 }}>
              {[0.9, 1, 1.1, 1.25].map(v => <Chip key={v} label={`${v}x`} active={Number(settings.font_scale) === v} onPress={() => set({ font_scale: v })} />)}
            </View>} />
          </Section>
          <Section>
            {[['haptics', 'Haptic feedback'], ['show_activity', 'Show activity status'], ['autoplay', 'Autoplay videos'], ['data_saver', 'Data saver mode'], ['quiet_hours', 'Quiet hours (22:00–07:00)']].map(([k, label]) => (
              <Row key={k} label={label} right={<Switch value={Boolean((settings as any)[k])} onChange={v => set({ [k]: v })} />} />
            ))}
          </Section>
          <Label>Feed</Label>
          <View style={{ flexDirection: 'row', flexWrap: 'wrap', gap: 8, paddingHorizontal: 4 }}>
            {['for_you', 'following', 'recent', 'reels'].map(m => <Chip key={m} label={m.replace('_', ' ')} active={settings.feed_mode === m} onPress={() => set({ feed_mode: m })} />)}
          </View>
          <Label>Language</Label>
          <View style={{ flexDirection: 'row', flexWrap: 'wrap', gap: 8, paddingHorizontal: 4 }}>
            {LANGS.map(([code, label]) => <Chip key={code} label={label} active={settings.language === code} onPress={async () => { set({ language: code }); await api('/api/settings/language', { method: 'POST', body: { language: code } }).catch(() => {}); showToast(`Language: ${label}`); }} />)}
          </View>
          <Label>Keyword filters (comma separated)</Label>
          <TextInput value={filterText} onChangeText={setFilterText} placeholder="spam, drama…" placeholderTextColor={t.muted}
            style={[styles.input, { backgroundColor: t.surface, borderColor: t.border, color: t.text }]}
            onBlur={() => set({ keyword_filters: filterText.split(',').map(s => s.trim()).filter(Boolean) })} />
        </>}

        {tab === 'privacy' && <>
          <Label>Who can…</Label>
          <Section>
            <Row label="Send me messages" value={settings.who_can_dm} right={<ChipSelect value={settings.who_can_dm} options={WHO} onChange={v => set({ who_can_dm: v })} />} />
            <Row label="Comment on my posts" value={settings.who_can_comment} right={<ChipSelect value={settings.who_can_comment} options={WHO} onChange={v => set({ who_can_comment: v })} />} />
            <Row label="Mention me" value={settings.allow_mentions} right={<ChipSelect value={settings.allow_mentions} options={WHO} onChange={v => set({ allow_mentions: v })} />} />
            <Row label="Sensitive content" value={settings.sensitive_content} right={<ChipSelect value={settings.sensitive_content} options={SENSITIVE} onChange={v => set({ sensitive_content: v })} />} />
            <Row label="Hide like counts on my posts" right={<Switch value={Boolean(settings.hide_like_counts)} onChange={v => set({ hide_like_counts: v })} />} />
          </Section>
          <Label>Account</Label>
          <Section>
            <Row label="Private account" value={privacy?.private_account ? 'Only approved followers see your posts' : 'Public account'} right={<Switch value={Boolean(privacy?.private_account)} onChange={async v => {
              await api('/api/settings', { method: 'PATCH', body: { private_account: v } }).catch(() => {});
              setPrivacy((p: any) => ({ ...p, private_account: v })); showToast(v ? 'Account is now private 🔒' : 'Account is now public'); refreshMe();
            }} />} />
            <Row label="Suggested accounts in Explore" right={<Switch value={Boolean(settings.suggested_accounts)} onChange={v => set({ suggested_accounts: v })} />} />
            <Row label="Personalised ads" right={<Switch value={Boolean(settings.personalized_ads)} onChange={v => set({ personalized_ads: v })} />} />
            <Row label="High contrast" right={<Switch value={Boolean(settings.high_contrast)} onChange={v => set({ high_contrast: v })} />} />
            <Row label="Reduce motion" right={<Switch value={Boolean(settings.reduce_motion)} onChange={v => set({ reduce_motion: v })} />} />
            <Row label="Blocked accounts" value={`${privacy?.blocked ?? 0} blocked`} onPress={async () => { const r = await api('/api/users/me/blocked').catch(() => null); showToast(r ? `${r.users?.length ?? 0} blocked users` : '—'); }} />
            <Row label="Muted accounts" value={`${privacy?.restricted ?? 0} restricted`} onPress={async () => { const r = await api('/api/users/me/muted').catch(() => null); showToast(r ? `${r.users?.length ?? 0} muted users` : '—'); }} />
            <Row label="Close friends" value="Manage from the Home story tray" />
          </Section>
        </>}

        {tab === 'notifications' && <>
          <Label>Push & in-app alerts</Label>
          <Section>
            {[['push_likes', 'Likes'], ['push_comments', 'Comments'], ['push_follows', 'New followers'], ['push_messages', 'Direct messages']].map(([k, label]) => (
              <Row key={k} label={label} right={<Switch value={Boolean((settings as any)[k])} onChange={v => set({ [k]: v })} />} />
            ))}
            <Row label="Quiet hours" value={settings.quiet_hours ? '22:00 – 07:00 muted' : 'Off'} right={<Switch value={Boolean(settings.quiet_hours)} onChange={v => set({ quiet_hours: v })} />} />
          </Section>
        </>}

        {tab === 'account' && <>
          <Label>Status</Label>
          <View style={{ paddingHorizontal: 4 }}>
            <TextInput value={status} onChangeText={setStatus} placeholder="What's your status?" placeholderTextColor={t.muted}
              style={[styles.input, { backgroundColor: t.surface, borderColor: t.border, color: t.text }]} />
            <Btn title="Set status" variant="outline" style={{ marginTop: 8 }} onPress={async () => {
              try { await api('/api/status', { method: 'POST', body: { status_text: status } }); showToast('Status updated ✨'); refreshMe(); } catch (e: any) { showToast(e.message); }
            }} />
          </View>
          <Label>Two-factor authentication</Label>
          <Section>
            {privacy?.two_factor ? (
              <Row label="2FA is enabled" value="Codes required at sign-in" right={<Btn title="Disable" variant="danger" onPress={async () => { await api('/api/auth/2fa/disable', { method: 'POST' }); showToast('2FA disabled'); refreshMe(); }} />} />
            ) : (
              <>
                <Row label="Secret" value={twoFaSecret || 'Tap setup to generate a TOTP secret'} onPress={setup2fa} />
                {twoFaSecret ? (
                  <View style={{ padding: 14 }}>
                    <Text style={{ color: t.text, fontFamily: 'monospace', letterSpacing: 2, fontSize: 15, textAlign: 'center' }}>{twoFaSecret}</Text>
                    <TextInput value={twoFaCode} onChangeText={setTwoFaCode} keyboardType="number-pad" maxLength={6} placeholder="6-digit code"
                      placeholderTextColor={t.muted} style={[styles.input, { backgroundColor: t.surface, borderColor: t.border, color: t.text, marginTop: 12, textAlign: 'center', letterSpacing: 6 }]} />
                    <Btn title="Enable 2FA" style={{ marginTop: 10 }} onPress={enable2fa} />
                  </View>
                ) : <Btn title="Set up 2FA" variant="outline" style={{ margin: 14 }} onPress={setup2fa} />}
              </>
            )}
          </Section>
          <Label>Change password</Label>
          <View style={{ paddingHorizontal: 4 }}>
            <TextInput value={currentPw} onChangeText={setCurrentPw} secureTextEntry placeholder="Current password" placeholderTextColor={t.muted} style={[styles.input, styles.inputGap, { backgroundColor: t.surface, borderColor: t.border, color: t.text }]} />
            <TextInput value={newPw} onChangeText={setNewPw} secureTextEntry placeholder="New password (8+ chars)" placeholderTextColor={t.muted} style={[styles.input, styles.inputGap, { backgroundColor: t.surface, borderColor: t.border, color: t.text }]} />
            <Btn title="Update password" variant="outline" style={{ marginTop: 8 }} onPress={doChange} />
          </View>
          <Label>Data</Label>
          <Section>
            <Row label="Download your data" value="JSON export of posts, chats, settings" onPress={async () => {
              try { const r = await api('/api/settings/export'); showToast(`Export ready: ${r.posts?.length || 0} posts, ${r.comments?.length || 0} comments`); }
              catch (e: any) { showToast(e.message); }
            }} />
            <Row label="Active sessions" onPress={async () => { try { const r = await api('/api/auth/sessions'); showToast(`${r.sessions?.length ?? 0} devices signed in`); } catch { } }} />
            <Row label="Log out of other devices" onPress={async () => { await api('/api/auth/logout-all', { method: 'POST' }).catch(() => {}); showToast('Other sessions ended'); }} />
            <Row label="Sign out of this device" onPress={logout} warning />
            <Row label="Deactivate account" onPress={deactivate} warning />
          </Section>
          <Label>Referral</Label>
          <Section>
            <Row label="Your invite code" value={user?.username ? `chitra.app/i/${user.username}` : ''} onPress={async () => {
              try { const r = await api('/api/referral'); showToast(`${r.code} · ${r.invited ?? 0} invited · ${r.badge}`); } catch { }
            }} />
          </Section>
        </>}

        {tab === 'server' && <>
          <Label>Backend URL</Label>
          <Text style={{ color: t.muted, fontSize: 12, marginBottom: 8, paddingHorizontal: 4 }}>
            Android emulators reach your laptop at http://10.0.2.2:4000. On a physical phone use your computer's LAN IP, e.g. http://192.168.1.20:4000.
          </Text>
          <TextInput value={server} onChangeText={setServer} autoCapitalize="none" autoCorrect={false} placeholder="http://10.0.2.2:4000"
            placeholderTextColor={t.muted} style={[styles.input, { backgroundColor: t.surface, borderColor: t.border, color: t.text }]} />
          <Btn title="Save server URL" style={{ marginTop: 10 }} onPress={async () => {
            setApiUrl(server); await api('/api/health').catch(() => { showToast('Server not reachable — check the URL'); });
            await api('/api/auth/logout', { method: 'POST' }).catch(() => {});
            showToast('Saved. Sign in again for the new server.'); onBack();
          }} />
          <Btn title="Test connection" variant="outline" style={{ marginTop: 8 }} onPress={async () => {
            try { const r = await api(`${server.replace(/\/$/, '')}/api/health`); showToast(`Connected to ${r.app} v${r.version}`); }
            catch (e: any) { showToast(e.message || 'Connection failed'); }
          }} />
        </>}
      </ScrollView>
    </View>
  );
}

function ChipSelect({ value, options, onChange }: { value: string; options: string[]; onChange: (v: string) => void }) {
  return (
    <View style={{ flexDirection: 'row', flexWrap: 'wrap', justifyContent: 'flex-end', gap: 6, flex: 1 }}>
      {options.map(o => <Chip key={o} label={o.replace('_', ' ')} active={value === o} onPress={() => onChange(o)} />)}
    </View>
  );
}
function Section({ children }: { children: React.ReactNode }) {
  const t = useAppTheme();
  return <View style={[styles.section, { backgroundColor: t.surface, borderColor: t.border }]}>{children}</View>;
}
function Label({ children }: { children: React.ReactNode }) {
  const t = useAppTheme();
  return <Text style={[styles.label, { color: t.muted }]}>{children}</Text>;
}

const styles = StyleSheet.create({
  header: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', paddingHorizontal: 14, height: 52, borderBottomWidth: 1 },
  title: { fontSize: 20, fontWeight: '800' },
  label: { fontSize: 12, fontWeight: '800', letterSpacing: 0.8, textTransform: 'uppercase', marginTop: 18, marginBottom: 8 },
  section: { borderRadius: 14, borderWidth: 1, overflow: 'hidden', marginBottom: 6 },
  input: { borderWidth: 1, borderRadius: 12, paddingHorizontal: 14, paddingVertical: 12, fontSize: 14 },
  inputGap: { marginTop: 8 },
});
