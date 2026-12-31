import React, { useCallback, useEffect, useState } from 'react';
import { FlatList, Pressable, RefreshControl, StyleSheet, Text, View } from 'react-native';
import { Heart, MessageCircle, UserPlus, AtSign, Eye, Send, Bell, CheckCheck, Trash2 } from 'lucide-react-native';
import { api, timeAgo } from '../api';
import { useApp } from '../store';
import { useAppTheme } from '../theme';
import { Avatar, Chip, EmptyState } from '../components/ui';
import type { Notification } from '../types';

const FILTERS = [['', 'All'], ['like', 'Likes'], ['comment', 'Comments'], ['follow', 'Follows'], ['mention', 'Mentions'], ['story_view', 'Story views'], ['message', 'Messages']];
const ICONS: Record<string, string> = { like: '♥', comment: '💬', follow: '➕', mention: '@', story_view: '👁', story_reply: '💬', message: '✉', share: '↗', follow_request: '📨', message_request: '📨' };

export function NotificationsScreen({ onOpenProfile, onOpenPost, onOpenInbox }: {
  onOpenProfile: (id: string) => void; onOpenPost: (id: string) => void; onOpenInbox: () => void;
}) {
  const t = useAppTheme();
  const { bumpNotifications, refreshTick, showToast } = useApp();
  const [items, setItems] = useState<Notification[]>([]);
  const [filter, setFilter] = useState('');
  const [unread, setUnread] = useState(0);
  const [refreshing, setRefreshing] = useState(false);

  const load = useCallback(async () => {
    try {
      const r = await api(`/api/notifications${filter ? `?type=${filter}` : ''}`);
      setItems(r.notifications || []);
      setUnread(r.unread_count || 0);
      bumpNotifications(r.unread_count || 0);
    } catch {}
    setRefreshing(false);
  }, [filter, bumpNotifications]);
  useEffect(() => { load(); }, [load, refreshTick]);

  const markRead = async (id?: string) => {
    await api('/api/notifications/read', { method: 'POST', body: id ? { id } : {} }).catch(() => {});
    load();
  };
  const clear = async () => {
    await api('/api/notifications', { method: 'DELETE' }).catch(() => {});
    showToast('Notifications cleared'); load();
  };

  return (
    <View style={{ flex: 1, backgroundColor: t.bg }}>
      <View style={[styles.header, { borderBottomColor: t.border }]}>
        <Text style={[styles.title, { color: t.text }]}>Activity</Text>
        <View style={{ flexDirection: 'row', gap: 6 }}>
          {unread > 0 && <Pressable onPress={() => markRead()} style={{ padding: 6 }}><CheckCheck size={20} color={t.accent} /></Pressable>}
          <Pressable onPress={clear} style={{ padding: 6 }}><Trash2 size={19} color={t.muted} /></Pressable>
        </View>
      </View>
      <View style={{ borderBottomWidth: 1, borderBottomColor: t.border }}>
        <FlatList horizontal data={FILTERS} keyExtractor={f => f[0]} contentContainerStyle={{ padding: 8, gap: 8 }}
          renderItem={({ item }) => <Chip label={item[1]} active={filter === item[0]} onPress={() => setFilter(item[0])} />} />
      </View>
      <FlatList
        data={items}
        keyExtractor={n => n.id}
        refreshControl={<RefreshControl refreshing={refreshing} onRefresh={() => { setRefreshing(true); load(); }} tintColor={t.accent} />}
        renderItem={({ item }) => (
          <Pressable onPress={() => {
            markRead(item.id);
            if (item.actor_id) onOpenProfile(item.actor_id);
            else if (item.type === 'message') onOpenInbox();
          }} style={({ pressed }) => [styles.row, { backgroundColor: !item.read ? t.accentSoft + '55' : pressed ? t.surface : 'transparent' }]}>
            <View style={{ position: 'relative' }}>
              <Avatar user={item.actor} size={44} />
              <View style={[styles.icon, { backgroundColor: t.accent }]}><Text style={{ fontSize: 10, color: '#FFF' }}>{ICONS[item.type] || '✨'}</Text></View>
            </View>
            <View style={{ flex: 1, marginLeft: 12 }}>
              <Text style={[styles.text, { color: t.text }]}>
                <Text style={{ fontWeight: '700' }}>{item.actor?.username || 'Chitra'}</Text>  {item.text}
              </Text>
              <Text style={[styles.time, { color: t.muted }]}>{timeAgo(item.created_at)}</Text>
            </View>
            {!item.read && <View style={{ width: 8, height: 8, borderRadius: 4, backgroundColor: t.accent }} />}
          </Pressable>
        )}
        ListEmptyComponent={<EmptyState icon="🔔" title="All caught up" subtitle="Likes, comments and follows will show up here." />}
      />
    </View>
  );
}

const styles = StyleSheet.create({
  header: { flexDirection: 'row', justifyContent: 'space-between', alignItems: 'center', paddingHorizontal: 14, height: 50, borderBottomWidth: 1 },
  title: { fontSize: 22, fontWeight: '900' },
  row: { flexDirection: 'row', alignItems: 'center', paddingHorizontal: 14, paddingVertical: 10 },
  text: { fontSize: 13, lineHeight: 18 },
  time: { fontSize: 11, marginTop: 3 },
  icon: { position: 'absolute', right: -2, bottom: -2, width: 17, height: 17, borderRadius: 9, alignItems: 'center', justifyContent: 'center', borderWidth: 1.5, borderColor: '#FFF' },
});
