# Security and privacy

Public Beta 1.0 is a testing release. It has no Windows Authenticode signature and has not undergone an independent security audit. The optional update verifier checks separately signed packages. No online update feed is configured in this release. Check Releases for new versions. Keep Windows and the WebView2 Evergreen Runtime current.

## Local data

- Normal browsing stores settings, bookmarks, history, download records and tab URLs under `%LOCALAPPDATA%\1le33et7Desktop`. The current profile is plaintext. WebView2 stores its own site data.
- The five local recovery snapshots use Windows Data Protection and include saved links. Clearing history does not remove snapshot links. Use **Backups and recovery** to delete snapshots. They depend on the Windows account and machine.
- Private windows and safe mode can leave temporary folders or downloaded files. They do not conceal traffic from websites or network operators.
- Search, site navigation, optional translation, passkeys and external services have their own data practices. Review prompts before sharing links or granting permissions.
- Normal windows periodically fetch HaGeZi lists from GitHub. The program checks hostnames locally. A new installation needs a successful initial list download. SmartScreen behavior depends on WebView2 and Windows policy.
- Secure DNS configuration is optional and affects Windows system-wide. Status shows configuration, not proof of encryption for each request. HTTP websites remain available.
- ClamAV is optional and separate. The supplied setup script downloads the pinned Windows package and checks its SHA-256. FreshClam retrieves signatures. The engine itself requires separate maintenance. Without the scanner, an explicit prompt precedes saving an unscanned file. Do not open held .partial files. The browser does not guarantee a file is safe.

## Known limitations

No full Chrome Web Store support. Some extensions, DRM video, site-specific picture-in-picture controls and notifications may not work. Public landing-page tests do not validate login, checkout or banking. Screen-reader and high-DPI testing remain incomplete. Suspension can delay background activity. Session recovery saves links and cannot restore unsaved documents or ongoing transfers. Bulk tab moves and profile recovery should be tested on disposable data first.

## Reporting vulnerabilities

Use **Security → Report a vulnerability** on GitHub if available. If unavailable, open an issue asking for a private reporting channel without disclosing details. Never upload profiles, cookies, passwords, private keys or sensitive URLs.
