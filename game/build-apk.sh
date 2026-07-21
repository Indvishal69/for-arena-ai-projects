#!/bin/bash

# Stack Tower - APK Build Script
# This script builds the Android APK

set -e

echo "🎮 Stack Tower - APK Build Script"
echo "=================================="

# Colors
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
RED='\033[0;31m'
NC='\033[0m' # No Color

# Check if we're in the game directory
if [ ! -f "package.json" ]; then
    echo -e "${RED}Error: Please run this script from the game directory${NC}"
    exit 1
fi

# Check for Java
if ! command -v java &> /dev/null; then
    echo -e "${RED}Error: Java is not installed${NC}"
    echo -e "${YELLOW}Please install JDK 17 or later:${NC}"
    echo "  - Download from: https://adoptium.net/"
    echo "  - Or run: ./setup-java.sh (if available)"
    exit 1
fi

# Check Java version
JAVA_VERSION=$(java -version 2>&1 | head -1 | cut -d'"' -f2 | cut -d'.' -f1)
if [ "$JAVA_VERSION" -lt 17 ]; then
    echo -e "${RED}Error: Java 17 or later is required${NC}"
    exit 1
fi

echo -e "${GREEN}✓ Java found${NC}"

# Check for Android SDK
if [ -z "$ANDROID_HOME" ] && [ -z "$ANDROID_SDK_ROOT" ]; then
    echo -e "${YELLOW}Android SDK not found in environment variables${NC}"
    echo -e "${YELLOW}Please set ANDROID_HOME or install Android SDK${NC}"
    
    # Check common locations
    if [ -d "$HOME/Android/Sdk" ]; then
        export ANDROID_HOME="$HOME/Android/Sdk"
        echo -e "${GREEN}✓ Found Android SDK at: $ANDROID_HOME${NC}"
    elif [ -d "/opt/android-sdk" ]; then
        export ANDROID_HOME="/opt/android-sdk"
        echo -e "${GREEN}✓ Found Android SDK at: $ANDROID_HOME${NC}"
    else
        echo -e "${RED}Android SDK not found. Please install it.${NC}"
        echo "Download from: https://developer.android.com/studio"
        exit 1
    fi
fi

echo -e "${GREEN}✓ Android SDK found: $ANDROID_HOME${NC}"

# Install dependencies
echo ""
echo "Installing npm dependencies..."
npm install

# Sync with Capacitor
echo ""
echo "Syncing web assets to Android..."
npx cap sync android

# Build APK
echo ""
echo "Building APK..."
cd android

# Accept licenses if needed
if [ -f "gradlew" ]; then
    chmod +x gradlew
    
    # Build debug APK
    ./gradlew assembleDebug
    
    # Find and show APK location
    APK_PATH=$(find . -name "*.apk" -type f 2>/dev/null | head -1)
    
    if [ -n "$APK_PATH" ]; then
        echo ""
        echo -e "${GREEN}✓ APK Built Successfully!${NC}"
        echo "📱 APK Location: $APK_PATH"
        echo ""
        # Copy to root of game folder
        cp "$APK_PATH" ../stack-tower.apk
        echo -e "${GREEN}✓ APK also copied to: stack-tower.apk${NC}"
    else
        echo -e "${RED}APK not found after build${NC}"
        exit 1
    fi
else
    echo -e "${RED}Error: gradlew not found${NC}"
    exit 1
fi

echo ""
echo -e "${GREEN}🎉 Build Complete!${NC}"
echo ""
echo "To install on connected device:"
echo "  adb install stack-tower.apk"
echo ""
