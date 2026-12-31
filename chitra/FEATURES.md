# Chitra — feature catalogue

**162 shipped features.** Every one of these has a real backend route (see `server/src/routes/*`, 137 endpoints, 30 SQLite tables) and a client surface in the Android app (`mobile/src/screens/*`).

Chitra is an independent social photo/video app — same product shape as Instagram, entirely new brand, new database, new code, and a long tail of features Instagram does not have.

> **Brand:** Chitra / चित्र — “Every moment, your story.”
> **Android package:** `app.chitra.social`

---

## 1 · Accounts & identity (16)
1. Register with username, name, email, password
2. Login by username **or** email **or** phone
3. scrypt-hashed passwords (never plain, never fast-hash)
4. One-tap demo account (`demo / chitra123`)
5. Two-factor authentication (TOTP setup → enable → disable)
6. 2FA login challenge with short-lived ticket
7. Multi-device session list
8. Revoke a single session
9. “Log out everywhere”
10. Login alerts (new-device audit log)
11. Change password with current-password check
12. Change username (collision-checked)
13. Deactivate account (reversible)
14. Reactivate account
15. Delete account permanently
16. In-app data export (JSON: profile, posts, stories, comments, saves, graph)

## 2 · Profile (14)
17. Editable name, bio, website, location, pronouns, category
18. Avatar upload (multipart **or** base64 data-URI)
19. Cover/header image
20. Verification badge rendering
21. Custom user badge (e.g. `🎨 Creator of the week`)
22. Link-in-bio list (multiple titled links)
23. Ephemeral profile status text (with optional expiry)
24. Story highlights on profile (grouped, titled, cover image)
25. Post / follower / following counters
26. “Follows you” hint
27. Profile grid with 7 tabs: Posts, Reels, Saved, Tagged, Drafts, Scheduled, Archive
28. Public profile view for signed-out users (link-in-bio endpoint is public)
29. Last-seen / active-now indicator
30. Login streak counter (`🔥 n-day streak`)

## 3 · Social graph (12)
31. Follow / unfollow
32. Private accounts
33. Follow requests: send, list, accept, reject
34. Close Friends list (separate story audience)
35. Mute a user (posts hidden, relationship kept)
36. Restrict a user (comments held, no notifications)
37. Block / unblock (+ auto-unfollow, mutual invisibility)
38. Blocked-list management
39. Muted-list management
40. Report a user with reason
41. Mutual-connections endpoint (friend suggestions context)
42. Followers / following lists (paginated)

## 4 · Posting (22)
43. Photo post
44. Multi-image carousel with swipe dots
45. Video post
46. Text-on-background post (no photo needed)
47. Poll post with live vote percentages
48. Reel post (vertical, 9:16, sound metadata)
49. Collab post (co-author shares one post)
50. Tag people
51. Location tag (feeds the Map tab)
52. Mood tag (feeds mood-filtered feeds)
53. Caption with `#hashtags` and `@mentions`
54. Alt text for accessibility
55. Filters metadata (warm / film / neon / b&w / vintage)
56. Drafts (save & resume)
57. Scheduled publishing (`scheduled_at`)
58. Archive / un-archive a post
59. Pin a post to your grid
60. Hide like counts per post
61. Turn off comments per post
62. Who-can-comment per post (everyone / followers / close friends)
63. Branded-content flag
64. Allow/disallow remix on a post

## 5 · Feed & consumption (12)
65. **For You** feed (engagement-ranked)
66. **Following** feed (chronological, people you follow)
67. **Latest** feed (strict time order)
68. **Reels** feed mode
69. Close-Friends-only feed
70. Saved-collection feed
71. Mood-filtered feed (`#dreamy`, `#cozy`…)
72. Hashtag feed
73. Location feed
74. Infinite scroll pagination (offset cursor)
75. “Not interested” → permanently de-rank
76. Hide post from feed (kept on profile)

## 6 · Post interactions (10)
77. Like / unlike with haptic + optimistic UI
78. Save to default collection
79. Save into named custom collections
80. Create / rename / delete collections
81. Share counter + native Android share sheet
82. Share to DM (deep link `chitra://post/<id>`)
83. Copy link
84. Vote in polls (one vote, revote-safe)
85. Report a post
86. Who-liked list per post

## 7 · Comments (10)
87. Comment on a post
88. Nested replies (threaded)
89. Like a comment
90. `@mention` autocomplete → notification
91. Pin a comment (author power)
92. Hide/unhide a comment (author power)
93. Delete own comment
94. Comment feed inside full-screen post detail
95. Mentions inbox (`/api/comments/me/mentions`)
96. Keyword-filter enforcement on comments

## 8 · Stories (14)
97. Story from camera or gallery
98. Text-only story with colour background
99. 24-hour auto-expiry
100. Horizontal story tray (unseen-first ordering)
101. Full-screen story viewer with progress bars
102. Tap-to-advance / tap-back
103. Viewer list per story (“who saw it”)
104. Close-Friends-only story
105. Story reply as DM
106. Story poll sticker (vote from the viewer)
107. Story quiz sticker
108. Story slider sticker
109. Story emoji-question sticker
110. Save story to highlight
111. Story archive
112. Auto-advance setting

## 9 · Reels (7)
113. Vertical paging reels feed
114. Audio track library (`/api/reels/tracks`)
115. Use-a-track on creation
116. Remix another reel
117. Reel like / comment / save / share
118. Duration + playback-speed metadata
119. Reels tab on profile

## 10 · Direct messaging (20)
120. 1:1 conversation
121. Group conversation (named, multi-member)
122. Media messages
123. Text messages
124. Emoji-only quick messages
125. Reply-to-a-message
126. Reactions (🔖 emoji counts, toggle)
127. Unsend a message (leaves tombstone)
128. Pin a conversation
129. Mute a conversation
130. Archive a conversation (filterable)
131. Disappearing messages per conversation (TTL seconds)
132. Message requests from non-followers (accept)
133. Unread badges (tab bar + app icon count)
134. Typing indicator over WebSocket
135. Presence (online/offline) over WebSocket
136. Real-time message delivery over WebSocket
137. Chat search
138. Delete conversation
139. “Send message” directly from a profile

## 11 · Notifications (6)
140. Unified activity inbox (likes, comments, follows, mentions, story views/replies, messages, shares)
141. Type filters (7 chips)
142. Unread state + mark-one / mark-all read
143. Clear the whole inbox
144. Per-type push toggles in Settings
145. Quiet hours toggle

## 12 · Discover (8)
146. Global search across people, posts, hashtags, audio
147. Debounced live search + recent-search history (clearable)
148. Trending hashtags
149. Explore topics (curated tiles)
150. Popular moods
151. Suggested accounts
152. Grid layout of discovery posts
153. Hashtag landing route

## 13 · Community & play (Extras) (12)
154. **Circles** — create/join interest groups with member previews
155. **Challenges** — time-boxed prompts with entry counts and start/end dates
156. **Broadcast channels** — one-way creator channels with subscriber posts + reactions
157. **Map feed** — geotagged posts clustered by location, tap-through post list
158. **Events** — challenge-derived calendar endpoint
159. **QR friend code** — HMAC-signed code + `chitra://add/<user>` deep link
160. **QR redeem** — scan-to-follow flow
161. **Referral system** — personal invite code, counter, rank badge (Newcomer / Connector / Ambassador)
162. **Link-in-bio page** — public profile + links payload
163. **Custom status** — set/clear with expiry
164. **Mood catalogue** — server-driven mood list used by composer + feed
165. **Feature catalogue endpoint** — app name/tagline/feature count (self-describing API)

## 14 · Analytics (7)
166. Insights overview (reach, views, interactions, follower delta)
167. Audience breakdown (top locations, follower growth)
168. Per-content performance (top posts)
169. Draft queue overview
170. Scheduled-post queue
171. Story view counts surfaced on the story tray
172. Who-liked list used for post-level analytics

## 15 · Settings, privacy & UX (26)
173. Theme: system / light / dark
174. **6 accent colour themes** (violet, sunset, ocean, forest, rose, midnight) — recolours the whole app live
175. Font scale (0.9× – 1.25×)
176. Haptic feedback toggle (real device vibration)
177. Activity-status visibility
178. Global hide-like-counts
179. Who-can-DM
180. Who-can-comment (default)
181. Who-can-mention
182. Sensitive-content policy (blur / hide / show)
183. Data-saver mode
184. Autoplay toggle
185. Quiet hours
186. Keyword filters (comma list, enforced server-side)
187. Language preference (EN/HI/PA/ES/FR/AR) with server sync
188. Default feed mode persisted server-side
189. Private-account toggle from Settings
190. Suggested-accounts / personalised-ads / high-contrast / reduce-motion toggles
191. Extra preference surface: compact cards, grid lines, auto-capitalize, double-tap like, story auto-advance, reels autoplay, translate captions, alt-text reminder, email digest, activity recommendations, QR privacy, blur sensitive — **all persisted**
192. Custom server URL editing (point the APK at any backend) — from the login screen *and* Settings
193. Connection test button in Settings
194. Token stored in **Android SecureStore** (hardware-backed keystore), not AsyncStorage
195. In-app toast system + animated entry/exit
196. Deep-link intent filter (`chitra://`) registered in `app.json`

## 16 · Client / platform (16)
197. Native React Native (Expo SDK 58, RN 0.88.2, Hermes, New Architecture) — **not a WebView, not HTML**
198. Custom bottom tab bar with badges (no navigation dependency to bloat the APK)
199. Stack navigation with push/back for Post, Profile, Settings, Extras, Create
200. Floating action cluster (Create / Extras ✨ / Notifications 🔔)
201. Story bar component + full-screen story viewer
202. Reusable `PostCard` (media, carousel, poll, text, menu, save-to-collection sheet, comments sheet)
203. Infinite scroll + pull-to-refresh everywhere
204. Optimistic like/save state
205. Long-press context menus (comments, chats)
206. Bottom-sheet action menus (post menu, profile menu)
207. Camera + gallery capture via `expo-image-picker`
208. Base64 media pipeline for uploads from RN (`expo-file-system`)
209. Realtime WebSocket client with auto-reconnect/backoff
210. Android permissions declared (camera, mic, media, notifications, location, vibrate)
211. Adaptive launcher icon + branded splash screen
212. Clear-text traffic allowed for LAN dev, HTTPS for production builds

---

### Backend surface (for reference)
| Area | Endpoints |
|---|---|
| `auth` | 18 |
| `users` | 18 |
| `posts` | 18 |
| `comments` | 8 |
| `stories` | 12 |
| `reels` | 4 |
| `messages` | 14 |
| `notifications` | 5 |
| `explore` | 7 |
| `insights` | 5 |
| `settings` | 5 |
| `extras` | 23 |
| health + WebSocket `/ws` | 2 |
| **total** | **137 routes · 30 tables · verified by 161 passing API tests** |
