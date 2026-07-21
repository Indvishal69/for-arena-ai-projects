# 🎮 Stack Tower - Viral Mobile Game

A fun and addictive stack tower game! Built with HTML5 Canvas and packaged for Android as an APK.

![Game Preview](https://via.placeholder.com/400x300/ff6b6b/ffffff?text=Stack+Tower)

## 🎯 Features

- **Simple Controls**: Tap to drop blocks and stack them
- **Perfect Hit System**: Land perfectly for bonus points and combo multipliers
- **Beautiful Graphics**: Gradient blocks, particle effects, and smooth animations
- **High Score Tracking**: Your best scores are saved locally
- **Offline Play**: Works without internet (when installed as PWA or APK)
- **Mobile Optimized**: Touch controls, responsive design

## 📱 Installation

### Option 1: Download APK
When the GitHub Actions workflow runs, the APK will be available in the Releases section or as an artifact.

### Option 2: Build from Source

**Prerequisites:**
- Node.js 16+
- Java JDK 17+
- Android SDK

```bash
# Clone the repository
git clone https://github.com/Indvishal69/for-arena-ai-projects.git
cd for-arena-ai-projects/game

# Install dependencies
npm install

# Build APK
chmod +x build-apk.sh
./build-apk.sh
```

### Option 3: Play Online (Instant)
Open `game/src/index.html` in any web browser to play immediately!

### Option 4: Install as PWA
1. Host the `game/src` folder on any web server
2. Open in Chrome on Android
3. Tap "Add to Home Screen"

## 🎮 How to Play

1. **Tap anywhere** to drop the moving block
2. **Stack blocks** on top of each other
3. **Land perfectly** to get bonus points
4. **Build the tallest tower** you can!

### Scoring
- Normal hit: +1 point
- Perfect hit: +10 points + combo bonus
- Consecutive perfects: +5 bonus per combo

## 🛠️ Tech Stack

- HTML5 Canvas (Game Engine)
- Vanilla JavaScript
- Capacitor (APK Packaging)
- PWA (Web App)

## 📂 Project Structure

```
game/
├── src/
│   ├── index.html       # Main game file
│   ├── manifest.json    # PWA manifest
│   ├── sw.js           # Service worker
│   └── icons/         # App icons
├── android/           # Android project
├── .github/           # GitHub Actions
├── build-apk.sh      # Build script
└── README.md         # Documentation
```

## 🔧 Development

```bash
# Run development server
cd game
npm start

# Update Capacitor
npx cap sync android
npx cap open android
```

## 🤝 Contributing

1. Fork the repository
2. Create your feature branch
3. Make your changes
4. Submit a pull request

## 📄 License

MIT License - feel free to use and modify!

---

**Made with ❤️ for mobile gaming**
