#!/bin/bash

# Stack Tower - Java & Android SDK Setup Script
# This script downloads and sets up Java 17 and Android SDK

set -e

echo "📦 Stack Tower - Development Environment Setup"
echo "=============================================="

# Colors
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
RED='\033[0;31m'
NC='\033[0m'

# Go to game directory
cd "$(dirname "$0")"

# Setup directories
mkdir -p tools
cd tools

# Download Java (Adoptium Temurin 17)
JAVA_DIR="jdk-17+35"
JAVA_ARCHIVE="OpenJDK17U-jdk_x64_linux_hotspot_17.0.2_8.tar.gz"

if [ ! -d "$JAVA_DIR" ]; then
    echo ""
    echo "Downloading Java 17..."
    curl -L -o "$JAVA_ARCHIVE" \
        "https://github.com/adoptium/temurin17-binaries/releases/download/jdk-17.0.2%2B8/OpenJDK17U-jdk_x64_linux_hotspot_17.0.2_8.tar.gz"
    
    echo "Extracting Java..."
    tar -xzf "$JAVA_ARCHIVE"
    rm "$JAVA_ARCHIVE"
    echo -e "${GREEN}✓ Java installed${NC}"
else
    echo -e "${GREEN}✓ Java already installed${NC}"
fi

# Setup environment
export JAVA_HOME="$(pwd)/$JAVA_DIR"
export PATH="$JAVA_HOME/bin:$PATH"

echo ""
echo -e "${GREEN}Java Version:${NC}"
java -version

# Download Android Command Line Tools
ANDROID_SDK_DIR="$(dirname "$(pwd)")/android-sdk"
mkdir -p "$ANDROID_SDK_DIR"

if [ ! -d "$ANDROID_SDK_DIR/cmdline-tools" ]; then
    echo ""
    echo "Downloading Android Command Line Tools..."
    curl -L -o cmdline-tools.zip \
        "https://dl.google.com/android/repository/commandlinetools-linux-11076708_latest.zip"
    
    echo "Extracting..."
    unzip -q cmdline-tools.zip
    mkdir -p "$ANDROID_SDK_DIR/cmdline-tools"
    mv cmdline-tools "$ANDROID_SDK_DIR/cmdline-tools/latest"
    rm cmdline-tools.zip
    echo -e "${GREEN}✓ Android Command Line Tools installed${NC}"
else
    echo -e "${GREEN}✓ Android Command Line Tools already installed${NC}"
fi

# Setup environment
export ANDROID_HOME="$ANDROID_SDK_DIR"
export ANDROID_SDK_ROOT="$ANDROID_SDK_DIR"
export PATH="$ANDROID_HOME/cmdline-tools/latest/bin:$ANDROID_HOME/platform-tools:$PATH"

# Install required SDK components
echo ""
echo "Installing Android SDK components..."
yes | sdkmanager --licenses > /dev/null 2>&1 || true
sdkmanager "platform-tools" "platforms;android-34" "build-tools;34.0.0" --sdk_root="$ANDROID_SDK_DIR"

echo -e "${GREEN}✓ Android SDK components installed${NC}"

echo ""
echo "=============================================="
echo -e "${GREEN}✓ Setup Complete!${NC}"
echo ""
echo "To build the APK, run:"
echo ""
echo "  export JAVA_HOME=\"$(pwd)/$JAVA_DIR\""
echo "  export ANDROID_HOME=\"$ANDROID_SDK_DIR\""
echo "  export PATH=\"\$JAVA_HOME/bin:\$ANDROID_HOME/cmdline-tools/latest/bin:\$ANDROID_HOME/platform-tools:\$PATH\""
echo "  cd .. && ./build-apk.sh"
echo ""
echo "Or simply run: ./build-apk.sh"
