import { WebSocketServer } from 'ws';
import { tokenUserId } from './auth.js';

const clients = new Map(); // userId -> Set<ws>

export function attachRealtime(server) {
  const wss = new WebSocketServer({ server, path: '/ws' });
  wss.on('connection', (ws, req) => {
    const url = new URL(req.url, 'http://localhost');
    const userId = tokenUserId(url.searchParams.get('token'));
    if (!userId) { ws.close(4001, 'Unauthorized'); return; }
    if (!clients.has(userId)) clients.set(userId, new Set());
    clients.get(userId).add(ws);
    ws.on('message', raw => {
      try {
        const msg = JSON.parse(String(raw));
        if (msg.type === 'ping') ws.send(JSON.stringify({ type: 'pong' }));
        if (msg.type === 'typing' && msg.conversationId) {
          sendToUser(msg.to, { type: 'typing', from: userId, conversationId: msg.conversationId });
        }
      } catch { /* ignore malformed frames */ }
    });
    ws.on('close', () => {
      const set = clients.get(userId);
      if (set) { set.delete(ws); if (!set.size) clients.delete(userId); }
    });
    broadcastPresence(userId, 'online');
  });
  return wss;
}

export function sendToUser(userId, payload) {
  const set = clients.get(userId);
  if (!set) return;
  const text = JSON.stringify(payload);
  for (const ws of set) if (ws.readyState === 1) ws.send(text);
}
export function broadcastPresence(userId, status) {
  for (const [id, set] of clients) {
    if (id === userId) continue;
    for (const ws of set) if (ws.readyState === 1) ws.send(JSON.stringify({ type: 'presence', userId, status }));
  }
}
export function onlineUsers() {
  return [...clients.keys()];
}
