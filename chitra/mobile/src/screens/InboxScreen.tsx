import React, { useCallback, useEffect, useRef, useState } from 'react';
import {
  FlatList, Image, KeyboardAvoidingView, Modal, Platform, Pressable, RefreshControl,
  ScrollView, StyleSheet, Text, TextInput, View,
} from 'react-native';
import {
  Send, Search, Plus, Pin, BellOff, Archive, Trash2, Smile, Clock, Users, ChevronLeft, X,
} from 'lucide-react-native';
import { api, mediaUrl, timeAgo } from '../api';
import { useApp } from '../store';
import { useAppTheme } from '../theme';
import { Avatar, Btn, EmptyState, Switch } from '../components/ui';
import type { Conversation, Message, User } from '../types';

export function InboxScreen({ onOpenProfile, onOpenCreate }: { onOpenProfile: (id: string) => void; onOpenCreate: () => void }) {
  const t = useAppTheme();
  const { bumpMessages, refreshTick, showToast } = useApp();
  const [convs, setConvs] = useState<Conversation[]>([]);
  const [requests, setRequests] = useState<User[]>([]);
  const [active, setActive] = useState<Conversation | null>(null);
  const [showNew, setShowNew] = useState(false);
  const [showRequests, setShowRequests] = useState(false);
  const [showArchived, setShowArchived] = useState(false);
  const [q, setQ] = useState('');
  const [users, setUsers] = useState<User[]>([]);
  const [refreshing, setRefreshing] = useState(false);

  const load = useCallback(async () => {
    try {
      const [c, r] = await Promise.all([
        api(`/api/messages/conversations?archived=${showArchived ? 1 : 0}`),
        api('/api/messages/requests'),
      ]);
      setConvs(c.conversations || []);
      setRequests(r.requests || []);
      bumpMessages((c.conversations || []).reduce((sum: number, x: Conversation) => sum + (x.unread_count || 0), 0));
    } catch {}
    setRefreshing(false);
  }, [showArchived, bumpMessages]);
  useEffect(() => { load(); }, [load, refreshTick]);

  const startChat = async (userId: string, isGroup = false) => {
    try {
      const r = await api('/api/messages/conversations', { method: 'POST', body: isGroup ? { type: 'group', title: 'New Group', user_ids: [userId] } : { user_id: userId } });
      setShowNew(false);
      setActive(r.conversation);
      load();
    } catch (e: any) { showToast(e.message); }
  };

  return (
    <View style={{ flex: 1, backgroundColor: t.bg }}>
      {!active ? (
        <>
          <View style={[styles.header, { borderBottomColor: t.border }]}>
            <Text style={[styles.title, { color: t.text }]}>Messages</Text>
            <View style={{ flexDirection: 'row', gap: 8 }}>
              <Pressable onPress={() => setShowRequests(true)} style={{ padding: 6 }}>
                <Users size={20} color={t.text} />
                {requests.length > 0 && <View style={styles.dotBadge}><Text style={styles.dotText}>{requests.length}</Text></View>}
              </Pressable>
              <Pressable onPress={() => setShowNew(true)} style={{ padding: 6 }}><Plus size={22} color={t.accent} /></Pressable>
              <Pressable onPress={() => setShowArchived(!showArchived)} style={{ padding: 6 }}><Archive size={19} color={showArchived ? t.accent : t.text} /></Pressable>
            </View>
          </View>
          <View style={{ paddingHorizontal: 12, paddingVertical: 8 }}>
            <View style={[styles.search, { backgroundColor: t.surface }]}>
              <Search size={16} color={t.muted} />
              <TextInput value={q} onChangeText={setQ} placeholder="Search chats" placeholderTextColor={t.muted} style={{ flex: 1, color: t.text, paddingHorizontal: 8 }} />
              {!!q && <Pressable onPress={() => setQ('')}><X size={16} color={t.muted} /></Pressable>}
            </View>
          </View>
          <FlatList
            data={convs.filter(c => c.title.toLowerCase().includes(q.toLowerCase()))}
            keyExtractor={c => c.id}
            refreshControl={<RefreshControl refreshing={refreshing} onRefresh={load} tintColor={t.accent} />}
            renderItem={({ item }) => (
              <Pressable onPress={() => setActive(item)} style={({ pressed }) => [styles.convRow, { backgroundColor: pressed ? t.surface : 'transparent' }]}>
                <Avatar user={item.members[0]} size={48} ring={item.unread_count ? t.accent : undefined} />
                <View style={{ flex: 1, marginLeft: 12 }}>
                  <View style={{ flexDirection: 'row', alignItems: 'center', gap: 6 }}>
                    <Text style={[styles.convName, { color: t.text }]} numberOfLines={1}>{item.title}</Text>
                    {item.pinned && <Pin size={12} color={t.accent} />}
                    {item.muted && <BellOff size={12} color={t.muted} />}
                    <Text style={[styles.time, { color: t.muted, marginLeft: 'auto' }]}>{timeAgo(item.last_message?.created_at || item.created_at)}</Text>
                  </View>
                  <Text style={[styles.preview, { color: item.unread_count ? t.text : t.muted }]} numberOfLines={1}>
                    {item.last_message?.unsent ? 'Message unsent' : item.last_message?.body || (item.last_message?.media ? '📷 Media' : 'Start a conversation')}
                  </Text>
                </View>
                {item.unread_count > 0 && <View style={styles.badge}><Text style={styles.badgeText}>{item.unread_count}</Text></View>}
              </Pressable>
            )}
            ListEmptyComponent={<EmptyState icon="💬" title="No conversations" subtitle="Tap + to start a chat or group." />}
          />
        </>
      ) : (
        <ChatView conversation={active} onBack={() => { setActive(null); load(); }} onOpenProfile={onOpenProfile} onChanged={load} />
      )}

      {/* New chat modal */}
      <Modal visible={showNew} animationType="slide" onRequestClose={() => setShowNew(false)}>
        <View style={[styles.modal, { backgroundColor: t.bg }]}>
          <View style={[styles.header, { borderBottomColor: t.border }]}>
            <Pressable onPress={() => setShowNew(false)}><X size={22} color={t.text} /></Pressable>
            <Text style={[styles.title, { color: t.text }]}>New message</Text>
            <Btn title="Group" variant="ghost" onPress={() => users[0] && startChat(users[0].id, true)} />
          </View>
          <FlatList data={users} keyExtractor={u => u.id} renderItem={({ item }) => (
            <Pressable onPress={() => startChat(item.id)} style={styles.convRow}>
              <Avatar user={item} size={42} />
              <View style={{ marginLeft: 12 }}>
                <Text style={{ color: t.text, fontWeight: '700' }}>{item.username}</Text>
                <Text style={{ color: t.muted, fontSize: 12 }}>{item.name}</Text>
              </View>
            </Pressable>
          )} />
        </View>
      </Modal>

      {/* Message requests modal */}
      <Modal visible={showRequests} animationType="slide" onRequestClose={() => setShowRequests(false)}>
        <View style={[styles.modal, { backgroundColor: t.bg }]}>
          <View style={[styles.header, { borderBottomColor: t.border }]}>
            <Pressable onPress={() => setShowRequests(false)}><X size={22} color={t.text} /></Pressable>
            <Text style={[styles.title, { color: t.text }]}>Message requests</Text>
            <View style={{ width: 30 }} />
          </View>
          {requests.length === 0 ? <EmptyState icon="📨" title="No pending requests" /> : (
            <FlatList data={requests} keyExtractor={u => u.id} renderItem={({ item }) => (
              <View style={styles.convRow}>
                <Avatar user={item} size={42} />
                <View style={{ flex: 1, marginLeft: 12 }}>
                  <Text style={{ color: t.text, fontWeight: '700' }}>{item.username}</Text>
                  <Text style={{ color: t.muted, fontSize: 12 }}>{item.name}</Text>
                </View>
                <Btn title="Accept" onPress={() => api(`/api/messages/requests/${item.id}/accept`, { method: 'POST' }).then(() => { load(); showToast('Request accepted'); })} />
              </View>
            )} />
          )}
        </View>
      </Modal>
    </View>
  );
}

function ChatView({ conversation, onBack, onOpenProfile, onChanged }: {
  conversation: Conversation; onBack: () => void; onOpenProfile: (id: string) => void; onChanged: () => void;
}) {
  const t = useAppTheme();
  const { showToast, haptic } = useApp();
  const [msgs, setMsgs] = useState<Message[]>([]);
  const [text, setText] = useState('');
  const [menu, setMenu] = useState(false);
  const [replyTo, setReplyTo] = useState<Message | null>(null);
  const [showEmojis, setShowEmojis] = useState(false);
  const scrollRef = useRef<any>(null);

  const load = useCallback(async () => {
    try { const r = await api(`/api/messages/conversations/${conversation.id}/messages`); setMsgs(r.messages || []); }
    catch (e: any) { showToast(e.message); }
  }, [conversation.id, showToast]);
  useEffect(() => { load(); }, [load]);

  const send = async (emoji?: string) => {
    const body = emoji || text.trim();
    if (!body) return;
    if (!emoji) setText('');
    setReplyTo(null); setShowEmojis(false); haptic();
    try {
      await api(`/api/messages/conversations/${conversation.id}/messages`, { method: 'POST', body: { body, reply_to_id: replyTo?.id } });
      api('/api/messages/typing', { method: 'POST', body: { conversation_id: conversation.id } }).catch(() => {});
      await load(); onChanged();
      setTimeout(() => scrollRef.current?.scrollToEnd({ animated: true }), 80);
    } catch (e: any) { showToast(e.message); }
  };
  const react = async (id: string, emoji: string) => {
    await api(`/api/messages/${id}/react`, { method: 'POST', body: { emoji } }).catch(() => {});
    load();
  };
  const patchConv = async (body: any) => {
    await api(`/api/messages/conversations/${conversation.id}`, { method: 'PATCH', body }).catch(() => {});
    setMenu(false); onChanged(); showToast('Updated');
  };

  return (
    <KeyboardAvoidingView style={{ flex: 1, backgroundColor: t.bg }} behavior={Platform.OS === 'ios' ? 'padding' : undefined}>
      <View style={[styles.header, { borderBottomColor: t.border }]}>
        <Pressable onPress={onBack} style={{ padding: 4 }}><ChevronLeft size={24} color={t.text} /></Pressable>
        <Pressable onPress={() => conversation.type === 'direct' && onOpenProfile(conversation.members.find(m => m.id !== conversation.members[0]?.id)?.id || conversation.members[0]?.id)} style={{ flexDirection: 'row', alignItems: 'center', gap: 10, flex: 1 }}>
          <Avatar user={conversation.members[0]} size={34} />
          <View>
            <Text style={{ color: t.text, fontWeight: '700' }}>{conversation.title}</Text>
            {conversation.disappearing_seconds > 0 && <Text style={{ color: t.accent, fontSize: 10 }}>⏱ Disappearing messages on</Text>}
          </View>
        </Pressable>
        <Pressable onPress={() => setMenu(!menu)} style={{ padding: 6 }}><Text style={{ color: t.accent, fontSize: 22 }}>⋯</Text></Pressable>
      </View>
      {menu && (
        <View style={[styles.chatMenu, { backgroundColor: t.surface, borderBottomColor: t.border }]}>
          <Pressable onPress={() => patchConv({ pinned: !conversation.pinned })}><Text style={{ color: t.text, padding: 10 }}>{conversation.pinned ? 'Unpin chat' : 'Pin chat'}</Text></Pressable>
          <Pressable onPress={() => patchConv({ muted: !conversation.muted })}><Text style={{ color: t.text, padding: 10 }}>{conversation.muted ? 'Unmute' : 'Mute notifications'}</Text></Pressable>
          <Pressable onPress={() => patchConv({ archived: true })}><Text style={{ color: t.text, padding: 10 }}>Archive chat</Text></Pressable>
          <Pressable onPress={() => patchConv({ disappearing_seconds: conversation.disappearing_seconds ? 0 : 3600 })}><Text style={{ color: t.text, padding: 10 }}>{conversation.disappearing_seconds ? 'Turn off disappearing' : 'Disappearing messages (1h)'}</Text></Pressable>
          <Pressable onPress={() => api(`/api/messages/conversations/${conversation.id}`, { method: 'DELETE' }).then(() => { onBack(); onChanged(); })}>
            <Text style={{ color: t.danger, padding: 10 }}>Delete conversation</Text>
          </Pressable>
        </View>
      )}
      <ScrollView ref={scrollRef} style={{ flex: 1, padding: 12 }} onContentSizeChange={() => scrollRef.current?.scrollToEnd({ animated: false })}>
        {msgs.map(m => (
          <View key={m.id} style={[styles.bubbleWrap, { alignItems: m.mine ? 'flex-end' : 'flex-start' }]}>
            <Pressable onLongPress={() => setReplyTo(m)} style={[styles.bubble, {
              backgroundColor: m.mine ? t.accent : t.surface2,
              borderBottomRightRadius: m.mine ? 4 : 16,
              borderBottomLeftRadius: m.mine ? 16 : 4,
            }]}>
              {m.unsent ? <Text style={{ color: t.muted, fontStyle: 'italic' }}>Message unsent</Text> : (
                <>
                  {!!m.reply_to_id && <Text style={{ color: t.muted, fontSize: 10 }}>↩ Replying</Text>}
                  {!!m.media && <Image source={{ uri: mediaUrl(m.media) }} style={styles.msgMedia} />}
                  {!!m.body && <Text style={{ color: m.mine ? '#FFF' : t.text, fontSize: 14 }}>{m.body}</Text>}
                  <Text style={{ color: m.mine ? 'rgba(255,255,255,0.7)' : t.muted, fontSize: 9, textAlign: 'right', marginTop: 4 }}>{timeAgo(m.created_at)}</Text>
                </>
              )}
            </Pressable>
            <View style={{ flexDirection: 'row', gap: 6, marginTop: 2 }}>
              {Object.entries(m.reactions || {}).map(([emoji, users]) => users.length ? (
                <Pressable key={emoji} onPress={() => react(m.id, emoji)} style={[styles.reaction, { backgroundColor: t.surface }]}>
                  <Text style={{ fontSize: 11 }}>{emoji} {users.length}</Text>
                </Pressable>
              ) : null)}
              {!m.unsent && <Pressable onPress={() => react(m.id, '❤️')} style={{ paddingHorizontal: 4 }}><Text style={{ fontSize: 11, color: t.muted }}>+ ♥</Text></Pressable>}
              {m.mine && !m.unsent && <Pressable onPress={() => api(`/api/messages/${m.id}`, { method: 'DELETE' }).then(load)}>
                <Text style={{ fontSize: 10, color: t.muted }}>Unsend</Text>
              </Pressable>}
            </View>
          </View>
        ))}
      </ScrollView>
      {replyTo && (
        <View style={[styles.replyBar, { backgroundColor: t.surface }]}>
          <Text style={{ color: t.text, flex: 1 }} numberOfLines={1}>Replying: {replyTo.body.slice(0, 60)}</Text>
          <Pressable onPress={() => setReplyTo(null)}><X size={16} color={t.muted} /></Pressable>
        </View>
      )}
      {showEmojis && (
        <View style={[styles.emojiBar, { backgroundColor: t.surface }]}>
          {['❤️', '😂', '🔥', '✨', '😮', '👏', '🙏', '☕'].map(e => (
            <Pressable key={e} onPress={() => send(e)} style={{ padding: 8 }}><Text style={{ fontSize: 22 }}>{e}</Text></Pressable>
          ))}
        </View>
      )}
      <View style={[styles.composer, { borderTopColor: t.border }]}>
        <Pressable onPress={() => setShowEmojis(!showEmojis)} style={{ padding: 6 }}><Smile size={22} color={t.muted} /></Pressable>
        <TextInput value={text} onChangeText={setText} placeholder="Message…" placeholderTextColor={t.muted}
          style={[styles.composerInput, { color: t.text }]} onSubmitEditing={() => send()} />
        <Pressable onPress={() => send()} style={{ padding: 6 }}><Send size={22} color={t.accent} /></Pressable>
      </View>
    </KeyboardAvoidingView>
  );
}

const styles = StyleSheet.create({
  header: { flexDirection: 'row', alignItems: 'center', justifyContent: 'space-between', paddingHorizontal: 12, height: 52, borderBottomWidth: 1 },
  title: { fontSize: 20, fontWeight: '800' },
  search: { flexDirection: 'row', alignItems: 'center', borderRadius: 10, paddingHorizontal: 10, paddingVertical: 8 },
  convRow: { flexDirection: 'row', alignItems: 'center', paddingHorizontal: 14, paddingVertical: 10 },
  convName: { fontSize: 14, fontWeight: '700', flexShrink: 1 },
  preview: { fontSize: 12, marginTop: 3 },
  time: { fontSize: 10 },
  badge: { backgroundColor: '#EF4444', borderRadius: 10, minWidth: 20, height: 20, alignItems: 'center', justifyContent: 'center', marginLeft: 8 },
  badgeText: { color: '#FFF', fontSize: 11, fontWeight: '700' },
  dotBadge: { position: 'absolute', top: 2, right: 2, backgroundColor: '#EF4444', borderRadius: 8, minWidth: 14, height: 14, alignItems: 'center', justifyContent: 'center' },
  dotText: { color: '#FFF', fontSize: 9, fontWeight: '700' },
  modal: { flex: 1 },
  chatMenu: { borderBottomWidth: 1 },
  bubbleWrap: { marginVertical: 4 },
  bubble: { maxWidth: '78%', borderRadius: 16, paddingHorizontal: 12, paddingVertical: 9 },
  msgMedia: { width: 180, height: 180, borderRadius: 10, marginBottom: 4 },
  reaction: { borderRadius: 10, paddingHorizontal: 6, paddingVertical: 2 },
  replyBar: { flexDirection: 'row', alignItems: 'center', paddingHorizontal: 14, paddingVertical: 8 },
  emojiBar: { flexDirection: 'row', justifyContent: 'space-around', paddingVertical: 6 },
  composer: { flexDirection: 'row', alignItems: 'center', borderTopWidth: 1, paddingHorizontal: 6, paddingVertical: 4 },
  composerInput: { flex: 1, paddingHorizontal: 8, fontSize: 15 },
});
