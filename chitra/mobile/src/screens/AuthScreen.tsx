import React, { useState } from 'react';
import { KeyboardAvoidingView, Platform, Pressable, ScrollView, StyleSheet, Text, TextInput, View } from 'react-native';
import { api, getApiUrl, saveAuth } from '../api';
import { useApp } from '../store';
import { useAppTheme } from '../theme';
import { Btn, BrandTitle } from '../components/ui';

export function AuthScreen() {
  const t = useAppTheme();
  const { login, register, refreshMe, showToast } = useApp();
  const [mode, setMode] = useState<'login' | 'register'>('login');
  const [identifier, setIdentifier] = useState('');
  const [username, setUsername] = useState('');
  const [name, setName] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [twoFa, setTwoFa] = useState<{ ticket: string } | null>(null);
  const [code, setCode] = useState('');
  const [serverUrl, setServerUrl] = useState(getApiUrl());
  const [editServer, setEditServer] = useState(false);
  const [busy, setBusy] = useState(false);

  const finishLogin = async (identifier: string, password: string) => {
    const res = await login(identifier, password);
    if (res.twoFactorTicket) {
      setTwoFa({ ticket: res.twoFactorTicket });
      showToast('2FA enabled — enter your 6-digit code');
    }
  };

  const submit = async () => {
    if (busy) return;
    setBusy(true);
    try {
      if (twoFa) {
        const r = await api<{ token: string }>('/api/auth/verify-2fa', { body: { ticket: twoFa.ticket, code } });
        await saveAuth(r.token);
        setTwoFa(null);
        await refreshMe();
        showToast('Signed in with 2FA 🔐');
        return;
      }
      if (mode === 'login') await finishLogin(identifier, password);
      else await register(username, name, email, password);
    } catch (e: any) {
      showToast(e.message);
    } finally { setBusy(false); }
  };

  const demoLogin = async () => {
    setBusy(true);
    try { await finishLogin('demo', 'chitra123'); }
    catch (e: any) { showToast(e.message); }
    finally { setBusy(false); }
  };

  const inputStyle = { backgroundColor: t.surface, borderColor: t.border, color: t.text, borderWidth: 1, borderRadius: 12, paddingHorizontal: 14, paddingVertical: 12, fontSize: 15 };

  return (
    <KeyboardAvoidingView style={{ flex: 1, backgroundColor: t.bg }} behavior={Platform.OS === 'ios' ? 'padding' : undefined}>
      <ScrollView contentContainerStyle={styles.container} keyboardShouldPersistTaps="handled">
        <View style={styles.logoBox}>
          <BrandTitle />
          <Text style={[styles.tagline, { color: t.muted }]}>Every moment, your story.</Text>
        </View>

        <Text style={[styles.title, { color: t.text }]}>{twoFa ? 'Two-factor check' : mode === 'login' ? 'Welcome back' : 'Create your account'}</Text>

        {twoFa ? (
          <TextInput value={code} onChangeText={setCode} keyboardType="number-pad" maxLength={6} placeholder="6-digit code" placeholderTextColor={t.muted} style={[inputStyle, { marginTop: 14, textAlign: 'center', letterSpacing: 6, fontSize: 22 }]} />
        ) : (
          <>
            {mode === 'register' && <>
              <TextInput value={name} onChangeText={setName} placeholder="Full name" placeholderTextColor={t.muted} style={[inputStyle, styles.field]} />
              <TextInput value={username} onChangeText={setUsername} autoCapitalize="none" placeholder="Username" placeholderTextColor={t.muted} style={[inputStyle, styles.field]} />
              <TextInput value={email} onChangeText={setEmail} autoCapitalize="none" keyboardType="email-address" placeholder="Email (optional)" placeholderTextColor={t.muted} style={[inputStyle, styles.field]} />
            </>}
            {mode === 'login' && (
              <TextInput value={identifier} onChangeText={setIdentifier} autoCapitalize="none" placeholder="Username, email or phone" placeholderTextColor={t.muted} style={[inputStyle, styles.field]} />
            )}
            <TextInput value={password} onChangeText={setPassword} secureTextEntry placeholder="Password" placeholderTextColor={t.muted} style={[inputStyle, styles.field]} />
          </>
        )}

        <Btn title={twoFa ? 'Verify & continue' : mode === 'login' ? 'Sign in' : 'Join Chitra'} onPress={submit} loading={busy} style={{ marginTop: 16 }} />

        {mode === 'login' && !twoFa && (
          <>
            <Btn title="Try demo account (demo / chitra123)" variant="outline" onPress={demoLogin} loading={busy} style={{ marginTop: 10 }} />
            <Pressable onPress={() => setMode('register')} style={{ marginTop: 18 }}>
              <Text style={{ color: t.accent, textAlign: 'center', fontWeight: '600' }}>New here? Create an account</Text>
            </Pressable>
          </>
        )}
        {mode === 'register' && (
          <Pressable onPress={() => setMode('login')} style={{ marginTop: 18 }}>
            <Text style={{ color: t.accent, textAlign: 'center', fontWeight: '600' }}>Already have an account? Sign in</Text>
          </Pressable>
        )}

        <Pressable onPress={() => setEditServer(!editServer)} style={{ marginTop: 30 }}>
          <Text style={{ color: t.muted, fontSize: 12, textAlign: 'center' }}>Server: {getApiUrl()} · tap to edit</Text>
        </Pressable>
        {editServer && (
          <View style={{ marginTop: 10 }}>
            <TextInput value={serverUrl} onChangeText={setServerUrl} autoCapitalize="none" autoCorrect={false}
              placeholder="http://10.0.2.2:4000" placeholderTextColor={t.muted} style={inputStyle} />
            <Btn title="Save server URL" variant="outline" style={{ marginTop: 8 }} onPress={async () => {
              await saveAuth(null, serverUrl);
              setEditServer(false);
              showToast('Server URL updated');
            }} />
          </View>
        )}
        <Text style={{ color: t.muted, fontSize: 11, textAlign: 'center', marginTop: 20 }}>
          Chitra v1.0 · Independent social app
        </Text>
      </ScrollView>
    </KeyboardAvoidingView>
  );
}

const styles = StyleSheet.create({
  container: { flexGrow: 1, justifyContent: 'center', padding: 24 },
  logoBox: { alignItems: 'center', marginBottom: 28 },
  tagline: { fontSize: 14, marginTop: 4 },
  title: { fontSize: 22, fontWeight: '800', marginBottom: 4 },
  field: { marginTop: 10 },
});
