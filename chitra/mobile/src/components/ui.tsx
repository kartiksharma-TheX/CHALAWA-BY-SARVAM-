import React from 'react';
import { ActivityIndicator, Image, Pressable, StyleSheet, Text, View } from 'react-native';
import { useAppTheme } from '../theme';
import { mediaUrl } from '../api';
import type { User } from '../types';

export function Avatar({ user, size = 40, ring, story }: { user?: Partial<User> | null; size?: number; ring?: string; story?: boolean }) {
  const t = useAppTheme();
  const uri = mediaUrl(user?.avatar || '');
  const inner = (
    <View style={[styles.avatarWrap, { width: size + (ring ? 6 : 0), height: size + (ring ? 6 : 0), borderRadius: (size + (ring ? 6 : 0)) / 2, borderWidth: ring ? 2.5 : 0, borderColor: ring || 'transparent' }]}>
      {uri ? (
        <Image source={{ uri }} style={{ width: size, height: size, borderRadius: size / 2, backgroundColor: t.surface2 }} />
      ) : (
        <View style={[styles.avatarFallback, { width: size, height: size, borderRadius: size / 2, backgroundColor: t.accentSoft }]}>
          <Text style={{ color: t.accent, fontWeight: '800', fontSize: size * 0.36 }}>
            {(user?.name || user?.username || '?').slice(0, 1).toUpperCase()}
          </Text>
        </View>
      )}
      {story && <View style={[styles.storyDot, { borderColor: t.bg, backgroundColor: t.accent }]} />}
    </View>
  );
  return inner;
}

export function BrandTitle({ small }: { small?: boolean }) {
  const t = useAppTheme();
  return (
    <Text style={[styles.brand, { fontSize: small ? 22 : 28, color: t.text }]}>
      <Text style={{ color: t.accent }}>Chitra</Text>
      <Text style={{ color: t.accent2 }}>.</Text>
    </Text>
  );
}

export function Btn({ title, onPress, variant = 'primary', disabled, loading, style }: {
  title: string; onPress?: () => void; variant?: 'primary' | 'outline' | 'ghost' | 'danger';
  disabled?: boolean; loading?: boolean; style?: any;
}) {
  const t = useAppTheme();
  const bg = variant === 'primary' ? t.accent : variant === 'danger' ? t.danger : 'transparent';
  const color = variant === 'primary' || variant === 'danger' ? '#FFFFFF' : t.text;
  return (
    <Pressable
      onPress={onPress}
      disabled={disabled || loading}
      style={({ pressed }) => [styles.btn, style, {
        backgroundColor: bg, borderWidth: variant === 'outline' ? 1.5 : 0,
        borderColor: t.border, opacity: disabled ? 0.5 : pressed ? 0.85 : 1,
      }]}
    >
      {loading ? <ActivityIndicator color={color} size="small" /> : <Text style={[styles.btnText, { color }]}>{title}</Text>}
    </Pressable>
  );
}

export function Chip({ label, active, onPress, emoji }: { label: string; active?: boolean; onPress?: () => void; emoji?: string }) {
  const t = useAppTheme();
  return (
    <Pressable onPress={onPress} style={[styles.chip, {
      backgroundColor: active ? t.accent : t.surface2, borderColor: active ? t.accent : t.border,
    }]}>
      <Text style={[styles.chipText, { color: active ? '#FFFFFF' : t.text }]}>{emoji ? `${emoji} ` : ''}{label}</Text>
    </Pressable>
  );
}

export function EmptyState({ icon, title, subtitle, action }: { icon?: string; title: string; subtitle?: string; action?: React.ReactNode }) {
  const t = useAppTheme();
  return (
    <View style={styles.empty}>
      <Text style={{ fontSize: 40 }}>{icon || '✨'}</Text>
      <Text style={[styles.emptyTitle, { color: t.text }]}>{title}</Text>
      {subtitle ? <Text style={[styles.emptySub, { color: t.muted }]}>{subtitle}</Text> : null}
      {action}
    </View>
  );
}

export function Row({ label, value, onPress, right, warning }: { label: string; value?: string; onPress?: () => void; right?: React.ReactNode; warning?: boolean }) {
  const t = useAppTheme();
  return (
    <Pressable onPress={onPress} disabled={!onPress} style={({ pressed }) => [styles.row, { backgroundColor: pressed && onPress ? t.surface2 : 'transparent' }]}>
      <View style={{ flex: 1 }}>
        <Text style={[styles.rowLabel, { color: warning ? t.danger : t.text }]}>{label}</Text>
        {value ? <Text style={[styles.rowValue, { color: t.muted }]}>{value}</Text> : null}
      </View>
      {right || (onPress ? <Text style={{ color: t.muted, fontSize: 18 }}>›</Text> : null)}
    </Pressable>
  );
}

export function Switch({ value, onChange }: { value: boolean; onChange: (v: boolean) => void }) {
  const t = useAppTheme();
  return (
    <Pressable onPress={() => onChange(!value)} style={[styles.switch, { backgroundColor: value ? t.accent : t.border }]}>
      <View style={[styles.knob, { transform: [{ translateX: value ? 18 : 2 }] }]} />
    </Pressable>
  );
}

export function VerifiedBadge() {
  const t = useAppTheme();
  return <Text style={{ color: t.accent, fontSize: 11 }}> ✔</Text>;
}

const styles = StyleSheet.create({
  avatarWrap: { alignItems: 'center', justifyContent: 'center' },
  avatarFallback: { alignItems: 'center', justifyContent: 'center' },
  storyDot: { position: 'absolute', right: 0, bottom: 0, width: 12, height: 12, borderRadius: 6, borderWidth: 2 },
  brand: { fontWeight: '900', letterSpacing: -0.8, fontFamily: 'System' },
  btn: { paddingVertical: 12, paddingHorizontal: 18, borderRadius: 12, alignItems: 'center', justifyContent: 'center', minHeight: 44 },
  btnText: { fontWeight: '700', fontSize: 14 },
  chip: { paddingVertical: 7, paddingHorizontal: 14, borderRadius: 20, borderWidth: 1, marginRight: 8 },
  chipText: { fontWeight: '600', fontSize: 13 },
  empty: { alignItems: 'center', justifyContent: 'center', padding: 40, gap: 8 },
  emptyTitle: { fontSize: 17, fontWeight: '700', textAlign: 'center' },
  emptySub: { fontSize: 13, textAlign: 'center', lineHeight: 19 },
  row: { paddingVertical: 13, paddingHorizontal: 16, flexDirection: 'row', alignItems: 'center', gap: 10 },
  rowLabel: { fontSize: 15, fontWeight: '600' },
  rowValue: { fontSize: 12, marginTop: 3 },
  switch: { width: 42, height: 24, borderRadius: 12, justifyContent: 'center' },
  knob: { width: 20, height: 20, borderRadius: 10, backgroundColor: '#FFFFFF', shadowColor: '#000', shadowOpacity: 0.2, shadowRadius: 2, elevation: 2 },
});
