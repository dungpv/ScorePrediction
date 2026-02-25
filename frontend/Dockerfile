# ── Stage 1: Build ─────────────────────────────────────────────────────────────
FROM node:20-alpine AS build
WORKDIR /app

# Restore node_modules first (cached unless package-lock.json changes)
COPY package.json package-lock.json ./
RUN npm ci

# Copy source and build
COPY . .

# VITE_API_URL is baked into the bundle at build time.
# Default: http://localhost:5050 (host-exposed backend port).
# Override via docker build --build-arg VITE_API_URL=http://your-server:5050
ARG VITE_API_URL=http://localhost:5050
ENV VITE_API_URL=$VITE_API_URL

RUN npm run build

# ── Stage 2: Serve with Nginx ──────────────────────────────────────────────────
FROM nginx:stable-alpine AS runtime

# Copy Vite production build
COPY --from=build /app/dist /usr/share/nginx/html

# Replace default Nginx config with our SPA-aware config
COPY nginx.conf /etc/nginx/conf.d/default.conf

EXPOSE 80

CMD ["nginx", "-g", "daemon off;"]
