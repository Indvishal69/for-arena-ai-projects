# GitHub Actions Workflow for APK Build

Save this file as `.github/workflows/build-apk.yml` in your repository to enable automatic APK builds.

```yaml
name: Build Android APK

on:
  push:
    branches: [ main, arena/* ]
  pull_request:
    branches: [ main ]
  workflow_dispatch:

jobs:
  build:
    runs-on: ubuntu-latest
    
    steps:
    - name: Checkout
      uses: actions/checkout@v4
    
    - name: Setup Node.js
      uses: actions/setup-node@v4
      with:
        node-version: '18'
        cache: 'npm'
        cache-dependency-path: game/package-lock.json
    
    - name: Install npm dependencies
      run: |
        cd game
        npm ci
    
    - name: Setup Java JDK
      uses: actions/setup-java@v4
      with:
        distribution: 'temurin'
        java-version: '17'
    
    - name: Setup Android SDK
      uses: android-actions/setup-android@v2
    
    - name: Sync Capacitor
      run: |
        cd game
        npx cap sync android
    
    - name: Build APK
      run: |
        cd game/android
        chmod +x gradlew
        ./gradlew assembleDebug --no-daemon
    
    - name: Upload APK
      uses: actions/upload-artifact@v4
      with:
        name: stack-tower-apk
        path: game/android/app/build/outputs/apk/debug/app-debug.apk
        retention-days: 30
```

After adding this file to your repository, GitHub will automatically:
1. Run the workflow on every push
2. Build the APK
3. Make it available as a downloadable artifact

The APK can be found at: `game/android/app/build/outputs/apk/debug/app-debug.apk`
