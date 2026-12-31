import React, { useState } from 'react';
import { ActivityIndicator, Animated, Pressable, StyleSheet, Text, View } from 'react-native';
import { SafeAreaProvider, SafeAreaView } from 'react-native-safe-area-context';
import { StatusBar } from 'expo-status-bar';
import { Bookmark, Home, MessageCircle, Plus, Search, Film, Bell } from 'lucide-react-native';
import { AppProvider, useApp } from './src/store';
import { ThemeContext, useAppTheme, useTheme } from './src/theme';
import { AuthScreen } from './src/screens/AuthScreen';
import { HomeScreen } from './src/screens/HomeScreen';
import { ExploreScreen } from './src/screens/ExploreScreen';
import { ReelsScreen } from './src/screens/ReelsScreen';
import { InboxScreen } from './src/screens/InboxScreen';
import { NotificationsScreen } from './src/screens/NotificationsScreen';
import { ProfileScreen } from './src/screens/ProfileScreen';
import { SettingsScreen } from './src/screens/SettingsScreen';
import { CreateScreen } from './src/screens/CreateScreen';
import { ExtrasScreen } from './src/screens/ExtrasScreen';
import { PostDetailScreen } from './src/screens/PostDetailScreen';
import { HashtagScreen } from './src/screens/HashtagScreen';

type Route =
  | { name: 'Home' } | { name: 'Explore' } | { name: 'Reels' } | { name: 'Inbox' } | { name: 'Me' }
  | { name: 'Notifications' } | { name: 'Profile'; userId?: string } | { name: 'Settings' }
  | { name: 'Extras' } | { name: 'Post'; postId: string } | { name: 'Create'; initial?: any }
  | { name: 'Hashtag'; tag: string };

function Shell() {
  const t = useAppTheme();
  const { ready, user, toast, unreadNotifications, unreadMessages } = useApp();
  const [stack, setStack] = useState<Route[]>([{ name: 'Home' }]);
  const [tab, setTab] = useState<'Home' | 'Explore' | 'Reels' | 'Inbox' | 'Me'>('Home');
  const route = stack[stack.length - 1];

  const push = (r: Route) => setStack(prev => [...prev, r]);
  const back = () => setStack(prev => (prev.length > 1 ? prev.slice(0, -1) : prev));
  const goTab = (next: 'Home' | 'Explore' | 'Reels' | 'Inbox' | 'Me') => { setTab(next); setStack([{ name: next }]); };

  if (!ready) {
    return (
      <View style={[styles.center, { backgroundColor: t.bg }]}>
        <ActivityIndicator size="large" color={t.accent} />
        <Text style={{ color: t.muted, marginTop: 12 }}>Connecting to Chitra…</Text>
      </View>
    );
  }
  if (!user) {
    return (
      <View style={{ flex: 1 }}>
        <AuthScreen />
        <Toast message={toast} />
      </View>
    );
  }

  const openPost = (p: any) => push({ name: 'Post', postId: typeof p === 'string' ? p : p.id });
  const openProfile = (id: string) => push({ name: 'Profile', userId: id });
  const openCreate = (initial?: any) => push({ name: 'Create', initial });

  let screen: React.ReactNode = null;
  switch (route.name) {
    case 'Home': screen = <HomeScreen onOpenProfile={openProfile} onOpenCreate={openCreate} onOpenStoryCreate={() => openCreate({ type: 'story' })} onOpenChat={() => goTab('Inbox')} onOpenComments={(p) => push({ name: 'Post', postId: p.id })} onOpenExtras={() => push({ name: 'Extras' })} />; break;
    case 'Explore': screen = <ExploreScreen onOpenProfile={openProfile} onOpenHashtag={(tag) => push({ name: 'Hashtag', tag })} onOpenPost={openPost} />; break;
    case 'Reels': screen = <ReelsScreen onOpenProfile={openProfile} onOpenComments={(p) => push({ name: 'Post', postId: p.id })} onOpenCreate={openCreate} />; break;
    case 'Inbox': screen = <InboxScreen onOpenProfile={openProfile} onOpenCreate={() => openCreate()} />; break;
    case 'Me': screen = <ProfileScreen onOpenProfile={openProfile} onOpenSettings={() => push({ name: 'Settings' })} onOpenCreate={() => openCreate()} onOpenPost={openPost} />; break;
    case 'Notifications': screen = <NotificationsScreen onOpenProfile={openProfile} onOpenPost={(id) => push({ name: 'Post', postId: id })} onOpenInbox={() => goTab('Inbox')} />; break;
    case 'Profile': screen = <ProfileScreen userId={route.userId} onOpenProfile={openProfile} onOpenSettings={() => push({ name: 'Settings' })} onOpenCreate={() => openCreate()} onOpenPost={openPost} />; break;
    case 'Settings': screen = <SettingsScreen onBack={back} />; break;
    case 'Extras': screen = <ExtrasScreen onBack={back} onOpenPost={openPost} onOpenProfile={openProfile} />; break;
    case 'Post': screen = <PostDetailScreen postId={route.postId} onBack={back} onOpenProfile={openProfile} onOpenChat={() => goTab('Inbox')} />; break;
    case 'Create': screen = <CreateScreen initial={route.initial} onDone={back} />; break;
    case 'Hashtag': screen = <HashtagScreen tag={route.tag} onBack={back} onOpenPost={openPost} onOpenProfile={openProfile} onOpenTag={(next) => push({ name: 'Hashtag', tag: next })} />; break;
  }

  const showTabs = ['Home', 'Explore', 'Reels', 'Inbox', 'Me'].includes(route.name);

  return (
    <View style={{ flex: 1, backgroundColor: t.bg }}>
      <SafeAreaView edges={['top']} style={{ flex: 1, backgroundColor: t.bg }}>
        <View style={{ flex: 1 }}>{screen}</View>
        {showTabs && (
          <View style={[styles.tabBar, { backgroundColor: t.bg, borderTopColor: t.border }]}>
            <TabIcon icon={<Home size={24} color={tab === 'Home' ? t.accent : t.muted} />} active={tab === 'Home'} onPress={() => goTab('Home')} />
            <TabIcon icon={<Search size={24} color={tab === 'Explore' ? t.accent : t.muted} />} active={tab === 'Explore'} onPress={() => goTab('Explore')} />
            <TabIcon icon={<Film size={24} color={tab === 'Reels' ? t.accent : t.muted} />} active={tab === 'Reels'} onPress={() => goTab('Reels')} />
            <TabIcon icon={<MessageCircle size={24} color={tab === 'Inbox' ? t.accent : t.muted} />} badge={unreadMessages} active={tab === 'Inbox'} onPress={() => goTab('Inbox')} />
            <TabIcon icon={<Bookmark size={24} color={tab === 'Me' ? t.accent : t.muted} />} active={tab === 'Me'} onPress={() => goTab('Me')} label="You" />
          </View>
        )}
        <View style={[styles.fabRow, { pointerEvents: 'box-none' }]}>
          <Pressable onPress={() => push({ name: 'Notifications' })} style={[styles.fab, { backgroundColor: t.surface, borderColor: t.border, right: showTabs ? 142 : 16 }]}>
            <Bell size={22} color={t.text} />
            {unreadNotifications > 0 && <View style={styles.badge}><Text style={styles.badgeText}>{unreadNotifications > 9 ? '9+' : unreadNotifications}</Text></View>}
          </Pressable>
          <Pressable onPress={() => push({ name: 'Extras' })} style={[styles.fab, { backgroundColor: t.surface, borderColor: t.border, right: 66 }]}>
            <Text style={{ fontSize: 18 }}>✨</Text>
          </Pressable>
          <Pressable onPress={() => openCreate()} style={[styles.fab, styles.create, { right: showTabs ? 16 : 16 }]}>
            <Plus size={26} color="#FFF" strokeWidth={2.6} />
          </Pressable>
        </View>
      </SafeAreaView>
      <Toast message={toast} />
    </View>
  );
}

function TabIcon({ icon, active, onPress, badge, label }: { icon: React.ReactNode; active: boolean; onPress: () => void; badge?: number; label?: string }) {
  const t = useAppTheme();
  return (
    <Pressable onPress={onPress} style={styles.tabBtn}>
      {icon}
      {!!badge && badge > 0 && <View style={styles.badge}><Text style={styles.badgeText}>{badge > 9 ? '9+' : badge}</Text></View>}
      {label && <Text style={{ fontSize: 9, color: active ? t.accent : t.muted, marginTop: 2 }}>{label}</Text>}
    </Pressable>
  );
}

function Toast({ message }: { message: string | null }) {
  const t = useAppTheme();
  const anim = useState(() => new Animated.Value(0))[0];
  React.useEffect(() => {
    if (message) {
      Animated.sequence([
        Animated.timing(anim, { toValue: 1, duration: 180, useNativeDriver: true }),
        Animated.delay(1800),
        Animated.timing(anim, { toValue: 0, duration: 220, useNativeDriver: true }),
      ]).start();
    }
  }, [message, anim]);
  if (!message) return null;
  const translateY = anim.interpolate({ inputRange: [0, 1], outputRange: [60, 0] });
  return (
    <Animated.View pointerEvents="none" style={[styles.toast, { backgroundColor: t.text, opacity: anim, transform: [{ translateY }] }]}>
      <Text style={{ color: t.bg, fontWeight: '600', fontSize: 13 }}>{message}</Text>
    </Animated.View>
  );
}

function Root() {
  return (
    <SafeAreaProvider>
      <AppProvider>
        <ThemedRoot />
      </AppProvider>
    </SafeAreaProvider>
  );
}

function ThemedRoot() {
  const { settings } = useApp();
  const theme = useTheme(settings);
  return (
    <ThemeContext.Provider value={theme}>
      <StatusBar style={theme.dark ? 'light' : 'dark'} />
      <Shell />
    </ThemeContext.Provider>
  );
}

export default function App() { return <Root />; }

const styles = StyleSheet.create({
  center: { flex: 1, alignItems: 'center', justifyContent: 'center' },
  tabBar: { flexDirection: 'row', borderTopWidth: 1, height: 56, alignItems: 'center', justifyContent: 'space-around', paddingHorizontal: 6 },
  tabBtn: { flex: 1, alignItems: 'center', justifyContent: 'center', position: 'relative', paddingVertical: 6 },
  badge: { position: 'absolute', top: 2, right: '30%', backgroundColor: '#EF4444', borderRadius: 9, minWidth: 17, height: 17, alignItems: 'center', justifyContent: 'center', paddingHorizontal: 3 },
  badgeText: { color: '#FFF', fontSize: 10, fontWeight: '800' },
  fabRow: { position: 'absolute', bottom: 66, right: 0, left: 0, height: 0 },
  fab: { position: 'absolute', bottom: 0, width: 50, height: 50, borderRadius: 16, borderWidth: 1, alignItems: 'center', justifyContent: 'center', elevation: 6, shadowColor: '#000', shadowOpacity: 0.18, shadowRadius: 8, shadowOffset: { width: 0, height: 4 } },
  create: { backgroundColor: '#7C3AED', borderColor: '#7C3AED', width: 54, height: 54, borderRadius: 18 },
  toast: { position: 'absolute', left: 24, right: 24, bottom: 96, borderRadius: 14, paddingVertical: 12, paddingHorizontal: 16, alignItems: 'center', elevation: 10 },
});
