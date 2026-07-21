# Enable GitHub Actions Workflows

To enable automatic APK builds, you need to grant workflow permissions:

## Steps:

1. Go to your repository: https://github.com/Indvishal69/for-arena-ai-projects

2. Click **Settings** tab

3. In the left sidebar, click **Actions** > **General**

4. Under **Workflow permissions**, select:
   - ✅ **Read and write permissions**

5. Click **Save**

6. Then push the workflow file:
   ```bash
   git add .github/workflows/build-apk.yml
   git commit -m "🔄 Enable auto-build APK workflow"
   git push origin main
   ```

7. Go to **Actions** tab to see the build running!

---

After enabling, the APK will be built automatically on every push and available as a download artifact.
