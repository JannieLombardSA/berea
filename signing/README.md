# Signing

`berea-trial.keystore.enc` is the **trial** signing key (alias `berea-trial`), encrypted with AES-256
(`openssl enc -aes-256-cbc -pbkdf2 -iter 600000`). Without its password the file is useless, so it can live in
this public repository.

- The password is the repository secret `TRIAL_KEYSTORE_PASS`. The same password protects the keystore and
  the key inside it. Jan keeps a copy offline.
- CI decrypts the file only to sign trial APKs, so each trial installs as an update over the last
  (`docs/STANDARD.md`, section 14).
- It is **never** used for a release. The release key is kept separately and never enters the repository,
  not even encrypted.

Certificate fingerprint (SHA-256):
`8D:B2:8E:69:D3:BC:6B:E4:3B:6F:FC:70:6A:18:A1:D9:4F:B0:E9:A0:D8:82:82:8D:A9:12:CD:4F:EA:AD:D7:C4`
