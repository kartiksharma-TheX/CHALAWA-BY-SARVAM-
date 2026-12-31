import React, { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react';
import * as Haptics from 'expo-haptics';
import { api, loadStoredAuth, saveAuth, wsUrl } from './api';
import { DEFAULT_THEME, ThemeContext, useTheme } from './theme';
import type { SettingsMap, User } from './types';

interface AppContextValue {
  ready: boolean;
  user: User | null;
  settings: SettingsMap;
  toast: string | null;
  showToast: (msg: string) => void;
  haptic: () => void;
  login: (identifier: string, password: string) => Promise<{ twoFactorTicket?: string }>;
  register: (username: string, name: string, email: string, password: string) => Promise<void>;
  logout: () => Promise<void>;
  refreshMe: () => Promise<void>;
  updateSettings: (patch: Partial<SettingsMap>) => Promise<void>;
  unreadNotifications: number;
  unreadMessages: number;
  bumpNotifications: (n: number) => void;
  bumpMessages: (n: number) => void;
  refreshTick: number;
  refreshAll: () => void;
}

const defaultSettings: SettingsMap = {
  theme: 'system', accent: 'violet', font_scale: 1, haptics: true, show_activity: true,
  hide_like_counts: false, who_can_dm: 'everyone', who_can_comment: 'everyone',
  allow_mentions: 'everyone', sensitive_content: 'blur', data_saver: false,
  autoplay: true, quiet_hours: false, push_likes: true, push_comments: true,
  push_follows: true, push_messages: true, keyword_filters: [], language: 'en', feed_mode: 'for_you',
};

const AppContext = createContext<AppContextValue | null>(null);

export function AppProvider({ children }: { children: React.ReactNode }) {
  const [ready, setReady] = useState(false);
  const [user, setUser] = useState<User | null>(null);
  const [settings, setSettings] = useState<SettingsMap>(defaultSettings);
  const [toast, setToast] = useState<string | null>(null);
  const [unreadNotifications, setUnreadNotifications] = useState(0);
  const [unreadMessages, setUnreadMessages] = useState(0);
  const [refreshTick, setRefreshTick] = useState(0);
  const theme = useTheme(settings);

  const showToast = useCallback((msg: string) => {
    setToast(msg);
    setTimeout(() => setToast((prev) => (prev === msg ? null : prev)), 2600);
  }, []);
  const haptic = useCallback(() => {
    if (settings.haptics) Haptics.impactAsync(Haptics.ImpactFeedbackStyle.Light).catch(() => {});
  }, [settings.haptics]);
  const bumpNotifications = useCallback((n: number) => setUnreadNotifications(n), []);
  const bumpMessages = useCallback((n: number) => setUnreadMessages(n), []);
  const refreshAll = useCallback(() => setRefreshTick((t) => t + 1), []);

  const refreshMe = useCallback(async () => {
    try {
      const res = await api<{ user: User; settings: SettingsMap }>('/api/auth/me');
      setUser(res.user);
      setSettings({ ...defaultSettings, ...res.settings });
      const [n, m] = await Promise.all([
        api<{ unread_count: number }>('/api/notifications').catch(() => ({ unread_count: 0 })),
        api<{ conversations: { unread_count: number }[] }>('/api/messages/conversations').catch(() => ({ conversations: [] })),
      ]);
      setUnreadNotifications(n.unread_count || 0);
      setUnreadMessages(m.conversations.reduce((sum, c) => sum + (c.unread_count || 0), 0));
    } catch {
      setUser(null);
      await saveAuth(null);
    }
  }, []);

  useEffect(() => {
    (async () => {
      const has = await loadStoredAuth();
      if (has) await refreshMe();
      setReady(true);
    })();
  }, [refreshMe]);

  // Realtime WebSocket for chat / typing / presence
  useEffect(() => {
    if (!user) return;
    let ws: WebSocket | null = null;
    let retry: ReturnType<typeof setTimeout> | null = null;
    let closed = false;
    const connect = () => {
      if (closed) return;
      try {
        ws = new WebSocket(wsUrl());
        ws.onmessage = (e) => {
          try {
            const msg = JSON.parse(String(e.data));
            if (msg.type === 'message') {
              setUnreadMessages((n) => n + 1);
              setRefreshTick((t) => t + 1);
            } else if (msg.type === 'typing' || msg.type === 'presence') {
              setRefreshTick((t) => t + 1);
            }
          } catch {}
        };
        ws.onclose = () => { if (!closed) retry = setTimeout(connect, 4000); };
        ws.onerror = () => { try { ws?.close(); } catch {} };
      } catch { retry = setTimeout(connect, 4000); }
    };
    connect();
    return () => { closed = true; if (retry) clearTimeout(retry); try { ws?.close(); } catch {} };
  }, [user?.id]);

  const login = useCallback(async (identifier: string, password: string) => {
    const res = await api<{ token?: string; user?: User; two_factor_required?: boolean; ticket?: string }>('/api/auth/login', { body: { identifier, password } });
    if (res.two_factor_required) return { twoFactorTicket: res.ticket || '' };
    await saveAuth(res.token || null);
    if (res.user) setUser(res.user);
    await refreshMe();
    if (res.user) showToast(`Welcome back, ${res.user.name.split(' ')[0]} ✨`);
    return {};
  }, [refreshMe, showToast]);

  const register = useCallback(async (username: string, name: string, email: string, password: string) => {
    const res = await api<{ token: string; user: User }>('/api/auth/register', { body: { username, name, email, password } });
    await saveAuth(res.token);
    setUser(res.user);
    await refreshMe();
    showToast('Welcome to Chitra! 🎉');
  }, [refreshMe, showToast]);

  const logout = useCallback(async () => {
    await api('/api/auth/logout', { method: 'POST' }).catch(() => {});
    await saveAuth(null);
    setUser(null);
    setSettings(defaultSettings);
    showToast('Signed out');
  }, [showToast]);

  const updateSettings = useCallback(async (patch: Partial<SettingsMap>) => {
    setSettings((prev) => ({ ...prev, ...patch }));
    try {
      await api('/api/settings', { method: 'PATCH', body: patch });
    } catch { /* keep local optimistic value */ }
  }, []);

  const value = useMemo<AppContextValue>(() => ({
    ready, user, settings, toast, showToast, haptic, login, register, logout, refreshMe,
    updateSettings, unreadNotifications, unreadMessages, bumpNotifications, bumpMessages, refreshTick, refreshAll,
  }), [ready, user, settings, toast, showToast, haptic, login, register, logout, refreshMe, updateSettings,
      unreadNotifications, unreadMessages, bumpNotifications, bumpMessages, refreshTick, refreshAll]);

  return (
    <AppContext.Provider value={value}>
      <ThemeContext.Provider value={theme}>{children}</ThemeContext.Provider>
    </AppContext.Provider>
  );
}

export function useApp() {
  const ctx = useContext(AppContext);
  if (!ctx) throw new Error('useApp must be used inside AppProvider');
  return ctx;
}
