# 🎮 Stack Tower - Viral Mobile Game

A fun and addictive stack tower game inspired by the popular Stack game! Built with HTML5 Canvas and packaged for Android as an APK.

![Stack Tower Game](https://img.shields.io/badge/Game-Stack%20Tower-ff6b6b?style=for-the-badge)
![Platform](https://img.shields.io/badge/Platform-Android%20%7C%20Web%20%7C%20PWA-4ecdc4?style=for-the-badge)
![License](https://img.shields.io/badge/License-MIT-yellow?style=for-the-badge)

## 🎯 Game Features

- **Addictive Gameplay**: Simple one-tap controls, hard to master
- **Perfect Hit Bonus**: Land blocks perfectly for extra points and combos
- **Combo System**: Chain perfect hits for massive score multipliers
- **High Score Tracking**: Local storage saves your best score
- **Beautiful Graphics**: Gradient blocks, particle effects, and smooth animations
- **Offline Support**: Works without internet (PWA)
- **Mobile Optimized**: Touch controls, responsive design

## 📱 How to Play

1. Tap anywhere to drop the moving block
2. Stack blocks on top of each other
3. Land as close to perfect as possible for bonus points
4. Build the tallest tower you can!

## 🚀 Installation Options

### Option 1: Download APK (Coming Soon)
The pre-built APK will be available in the releases section.

### Option 2: Build Your Own APK

#### Prerequisites
- Node.js 16+ and npm
- Java Development Kit (JDK) 17+
- Android SDK

#### Quick Build

```bash
# Install dependencies
npm install

# Sync web assets to Android
npx cap sync android

# Build APK
cd android && ./gradlew assembleDebug
```

The APK will be at: `android/app/build/outputs/apk/debug/app-debug.apk`

### Option 3: One-Click Build Script

```bash
# Make scripts executable
chmod +x build-apk.sh
chmod +x setup-android.sh

# Setup Java and Android SDK (first time only)
./setup-android.sh

# Build the APK
./build-apk.sh
```

### Option 4: Web Version (Instant)

Open `src/index.html` in any browser to play immediately!

### Option 5: Install as PWA

1. Open the web version in Chrome on Android
2. Tap "Add to Home Screen"
3. Play as a native app!

## 📂 Project Structure

```
game/
├── src/
│   ├── index.html          # Main game
│   ├── manifest.json       # PWA manifest
│   ├── sw.js               # Service worker
│   └── icons/              # App icons
├── android/                # Android native project
├── capacitor.config.json   # Capacitor config
├── package.json            # Dependencies
├── build-apk.sh           # Build script
└── README.md              # This file
```

## 🎮 Game Mechanics

### Scoring
- **Normal Hit**: +1 point
- **Perfect Hit**: +10 points + combo bonus
- **Combo Multiplier**: Each consecutive perfect adds +5 bonus

### Perfect Hit Zone
Blocks must land within 5 pixels of perfect alignment to count as perfect.

### Colors
Blocks cycle through 16 beautiful gradient colors as you stack higher.

## 🔧 Development

### Run Web Server
```bash
npm start
```

### Update Capacitor
```bash
npx cap sync
npx cap open android
```

### Customization
Edit `src/index.html` to customize:
- Block colors in `CONFIG.colors`
- Game speed in `CONFIG`
- UI styling in the `<style>` section

## 📦 Tech Stack

- **Game Engine**: HTML5 Canvas + Vanilla JavaScript
- **Mobile Framework**: Capacitor
- **Build Tools**: Gradle, npm
- **PWA**: Service Worker, Web App Manifest

## 🌐 Browser Support

- ✅ Chrome (Desktop & Mobile)
- ✅ Firefox
- ✅ Safari (iOS & Desktop)
- ✅ Edge
- ✅ Opera

## 📄 License

MIT License - Feel free to use and modify!

## 🤝 Contributing

1. Fork the repository
2. Create a feature branch
3. Make your changes
4. Submit a pull request

---

Made with ❤️ for mobile gaming
