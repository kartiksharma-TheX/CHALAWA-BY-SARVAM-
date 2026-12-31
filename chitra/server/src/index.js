import express from 'express';
import cors from 'cors';
import http from 'node:http';
import path from 'node:path';
import fs from 'node:fs';
import { fileURLToPath } from 'node:url';
import { UPLOADS_DIR, db } from './db.js';
import { seedIfEmpty } from './seed.js';
import { optionalAuth } from './auth.js';
import { attachRealtime } from './realtime.js';

import authRoutes from './routes/auth.js';
import userRoutes from './routes/users.js';
import postRoutes from './routes/posts.js';
import commentRoutes from './routes/comments.js';
import storyRoutes from './routes/stories.js';
import reelRoutes from './routes/reels.js';
import messageRoutes from './routes/messages.js';
import notificationRoutes from './routes/notifications.js';
import exploreRoutes from './routes/explore.js';
import insightsRoutes from './routes/insights.js';
import settingsRoutes from './routes/settings.js';
import extrasRoutes from './routes/extras.js';

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const ROOT = path.join(__dirname, '..', '..');

seedIfEmpty();

export function createApp() {
  const app = express();
  app.disable('x-powered-by');
  app.use(cors());
  app.use(express.json({ limit: '30mb' }));
  app.use(express.urlencoded({ extended: true, limit: '30mb' }));
  app.use('/uploads', express.static(UPLOADS_DIR, { maxAge: '7d' }));

  app.get('/api/health', (_req, res) => {
    res.json({ status: 'ok', app: 'Chitra', version: '1.0.0', time: new Date().toISOString(),
      users: db.prepare('SELECT COUNT(*) c FROM users').get().c,
      posts: db.prepare('SELECT COUNT(*) c FROM posts').get().c });
  });
  app.use('/api/auth', authRoutes);
  app.use('/api/users', userRoutes);
  app.use('/api/posts', postRoutes);
  app.use('/api/comments', commentRoutes);
  app.use('/api/stories', storyRoutes);
  app.use('/api/reels', reelRoutes);
  app.use('/api/messages', messageRoutes);
  app.use('/api/notifications', notificationRoutes);
  app.use('/api/explore', exploreRoutes);
  app.use('/api/insights', insightsRoutes);
  app.use('/api/settings', settingsRoutes);
  app.use('/api', extrasRoutes);

  // Error handler for multer / JSON parsing / unexpected errors
  app.use((err, _req, res, _next) => {
    const status = err.status || (err.code === 'LIMIT_FILE_SIZE' ? 413 : 400);
    res.status(status).json({ error: err.message || 'Request failed' });
  });

  // Serve built web assets if present (optional, not required for Android client)
  const webDist = path.join(ROOT, 'web', 'dist');
  if (fs.existsSync(webDist)) {
    app.use(express.static(webDist));
    app.get('*', (_req, res) => res.sendFile(path.join(webDist, 'index.html')));
  }
  return app;
}

const isMain = process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url);
if (isMain) {
  const port = Number(process.env.PORT) || 4000;
  const app = createApp();
  const server = http.createServer(app);
  attachRealtime(server);
  server.listen(port, '0.0.0.0', () => {
    console.log(`Chitra API listening on http://0.0.0.0:${port}`);
    console.log(`Demo login: demo / chitra123`);
  });
}
