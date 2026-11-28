# GitHub Pages deployment

This repository deploys a **static file-governance UI preview** to GitHub Pages. The ASP.NET Core API, SQL Server and private file storage are not hosted by GitHub Pages.

## One-time repository setup

1. Open this repository on GitHub.
2. Go to **Settings → Pages**.
3. Under **Build and deployment**, set **Source** to **GitHub Actions**.
4. Save the setting.

The workflow cannot create the initial Pages site itself because the repository-scoped GitHub Actions token does not have repository-administration permission to enable Pages.

## Deploy

After enabling Pages, open **Actions → Deploy File Governance Preview to GitHub Pages → Run workflow**, choose the \`main\` branch, and run it. Future pushes to \`main\` deploy automatically.

Expected preview URL:

https://gautam-vatsam.github.io/dotnet-api-security-file-governance/

## Preview vs. backend

The Pages build sets \`VITE_STATIC_DEMO=true\`. Its sample files and audit feed are browser-local demonstration data. Choosing a file only adds a mock record to the preview; no bytes are uploaded to any server. Download/delete buttons simulate UI states only.

Run the ASP.NET Core API locally to exercise file-signature checks and owner-scoped storage. Production use needs a real identity provider, private Azure Blob Storage, malware scanning/quarantine, migrations, tenant isolation and security testing.
