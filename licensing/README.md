# Licensing keys

- `auroramic-public.pem` — public key embedded in the app (safe to share).
- `auroramic-private.pem` — **secret**. It is git-ignored and must never be
  committed, shared or shipped in a binary. Back it up somewhere safe (password
  manager / HSM). Losing it means you cannot issue new licenses for this public
  key; leaking it lets anyone forge Pro keys.

Generate a fresh pair (only if you intentionally rotate the public key):

```bash
openssl ecparam -name prime256v1 -genkey -noout -out licensing/keys/auroramic-private.pem
openssl ec -in licensing/keys/auroramic-private.pem -pubout -out licensing/keys/auroramic-public.pem
```

Then update `publicKeyPem` in `AuroraMic.Shared/Licensing.fs` and publish a new
release. Existing keys signed with the old private key will no longer verify.
