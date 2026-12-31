export interface User {
  id: string;
  username: string;
  name: string;
  bio: string;
  website?: string;
  location?: string;
  pronouns?: string;
  category?: string;
  avatar: string;
  cover?: string;
  verified: boolean;
  private: boolean;
  badge?: string;
  status_text?: string;
  link_in_bio?: { title: string; url: string }[];
  streak?: number;
  last_seen?: string | null;
  created_at: string;
  counts: { posts: number; followers: number; following: number };
  following?: boolean;
  follower?: boolean;
  blocked?: boolean;
  muting?: boolean;
  restricted?: boolean;
  close_friend?: boolean;
  highlights?: Highlight[];
  active_stories?: { id: string; media: string; caption: string; created_at: string }[];
}

export interface Comment {
  id: string;
  user: User;
  text: string;
  parent_id: string | null;
  pinned: boolean;
  hidden?: boolean;
  like_count: number;
  liked: boolean;
  created_at: string;
}

export interface Post {
  id: string;
  user: User;
  type: 'image' | 'carousel' | 'video' | 'text' | 'poll' | 'reel';
  caption: string;
  media: string[];
  location: string;
  alt_text?: string;
  mood?: string;
  filter?: string;
  sound?: string;
  hashtags: string[];
  tagged_users?: User[];
  collab_with?: User[];
  poll?: { question: string; options: { text: string; votes: number }[]; voters: string[] };
  reel_meta?: { duration?: number; speed?: number; audio?: string };
  who_can_comment?: string;
  comments_disabled?: boolean;
  hide_likes?: boolean;
  branded_content?: boolean;
  allow_remix?: boolean;
  is_draft?: boolean;
  scheduled_at?: string | null;
  archived?: boolean;
  pinned?: boolean;
  hide_likes_count?: boolean;
  like_count: number | null;
  comment_count: number;
  share_count: number;
  liked: boolean;
  saved: boolean;
  comments?: Comment[];
  created_at: string;
}

export interface Story {
  id: string;
  user_id: string;
  media: string;
  media_type: string;
  caption: string;
  background: string;
  stickers: any[];
  close_friends_only: boolean;
  views_count: number;
  viewed?: boolean;
  archived?: boolean;
  created_at: string;
  expires_at: string;
}

export interface StoryGroup {
  user: User;
  stories: Story[];
  seen: boolean;
}

export interface Highlight {
  id: string;
  title: string;
  cover: string;
  story_ids: string[];
  created_at: string;
}

export interface Message {
  id: string;
  conversation_id: string;
  sender_id: string;
  type: string;
  body: string;
  media: string;
  reply_to_id?: string | null;
  reactions: Record<string, string[]>;
  unsent: boolean;
  mine: boolean;
  created_at: string;
}

export interface Conversation {
  id: string;
  type: 'direct' | 'group';
  title: string;
  avatar: string;
  members: User[];
  pinned: boolean;
  muted: boolean;
  archived: boolean;
  unread_count: number;
  disappearing_seconds: number;
  last_message: Message | null;
  created_at: string;
}

export interface Notification {
  id: string;
  user_id: string;
  actor_id: string | null;
  actor: User | null;
  type: string;
  entity_id: string;
  text: string;
  read: number;
  created_at: string;
}

export interface SettingsMap {
  theme: 'system' | 'light' | 'dark';
  accent: string;
  font_scale: number;
  haptics: boolean;
  show_activity: boolean;
  hide_like_counts: boolean;
  who_can_dm: string;
  who_can_comment: string;
  allow_mentions: string;
  sensitive_content: string;
  data_saver: boolean;
  autoplay: boolean;
  quiet_hours: boolean;
  push_likes: boolean;
  push_comments: boolean;
  push_follows: boolean;
  push_messages: boolean;
  keyword_filters: string[];
  language: string;
  feed_mode: string;
  [key: string]: any;
}
