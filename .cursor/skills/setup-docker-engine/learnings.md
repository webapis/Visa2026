# Learnings (append-only): setup-docker-engine

**Purpose:** Record **try → test → fix** on real hosts so Docker install and compose get faster on the next server.

**Maturity loop:** [on-prem-deploy/MATURITY.md](../on-prem-deploy/MATURITY.md)

**Target (current):** **Ubuntu on-prem LAN** — [docs/ON_PREM_LINUX_SERVER.md](../../../docs/ON_PREM_LINUX_SERVER.md) · `scripts/linux/`

**Legacy entries** below (2026-05-25 …) are **Windows Server + WSL** — keep for history; new entries should tag **linux** or **wsl-legacy**.

**Not here:** DigitalOcean droplet deploy — [visa2026-droplet-prod-deploy](../visa2026-droplet-prod-deploy/SKILL.md).

## Entry template

```markdown
### YYYY-MM-DD — <short title> (<host or context>)

- **Symptom**:
- **Try**:
- **Test**:
- **Fix**:
- **Prevent**:
- **Skill**: setup-docker-engine
```

Promote to [SKILL.md](./SKILL.md) **scenarios** after **2+** hosts.

---

## Entries

### 2026-05-25 — Scenario catalog in SKILL.md

- **Symptom**: Install or compose fails; unclear whether network, WSL, or env.
- **Try**: Map symptom to scenario table before next command.
- **Test**: Gate 0 / hello-world / `compose ps` / HTTP.
- **Fix**: Use **SKILL.md** *Scenarios* (**G0–E**); **G0** → windows-server-setup.
- **Prevent**: Gate 0 before Step 1; hello-world before compose pull.
- **Skill**: setup-docker-engine

---

### 2026-05-25 — Docker install started before WSL/systemd ready

- **Symptom**: `Install-WslDockerEngine.ps1` on host with no Ubuntu or **Stopped** WSL; compose/containers fail later.
- **Try**: Started setup-docker-engine without Gate 0.
- **Test**: Prereq **FAIL** on WSL or systemd.
- **Fix**: Complete **legacy-on-prem-windows-setup** first; Gate 0 **FAIL=0**.
- **Prevent**: Hard dependency in both skills.
- **Skill**: setup-docker-engine

---

### 2026-05-25 — Docker install looked “stuck” in PowerShell wrapper

- **Symptom**: No output after `==> Installing Docker Engine inside WSL`; no `/var/log/visa-docker-install.log`.
- **Try**: `Install-WslDockerEngine.ps1 -SkipWslInstall -SkipSystemdConfig` only.
- **Test**: Direct bash shows apt progress.
- **Fix**: `wsl -d Ubuntu -u root -- bash /mnt/c/WslDocker-Setup/install-docker-engine.sh`
- **Prevent**: Expect **10–30 min** for first `apt`; use direct bash for visibility (**B1**).
- **Skill**: setup-docker-engine

---

### 2026-05-25 — `Start-Visa2026Compose.ps1` stalls after `WSL path:`

- **Symptom**: No further output during pull.
- **Try**: Wait on PS wrapper.
- **Test**: Manual `compose pull` in second window progresses.
- **Fix**: Wait, or `wsl ... bash -lc "cd /mnt/c/visa2026 && docker compose ... up -d"`.
- **Prevent**: First pull (app + SQL 2025) can take **15+ minutes** (**C5**).
- **Skill**: setup-docker-engine

---

### 2026-05-25 — WSL **Stopped** → containers **Exited** (`10.100.128.25`)

- **Symptom**: `docker ps` empty or **Exited**; `wsl -l -v` → Ubuntu **Stopped**; browser **connection refused**.
- **Try**: Hit HTTP without checking WSL.
- **Test**: `wsl -l -v` → **Stopped**.
- **Fix**: `vmIdleTimeout=-1` in `.wslconfig`; `wsl --shutdown` once; `docker compose up -d`; keep Ubuntu **Running**.
- **Prevent**: windows-server-setup Step 1c; do not `wsl --shutdown` during ops (**C4**).
- **Skill**: setup-docker-engine

---

### 2026-05-26 — Skill refocus: Ubuntu on-prem (not WSL)

- **Symptom**: Skill/docs still described WSL + `scripts/legacy/on-prem-windows`.
- **Fix**: [SKILL.md](./SKILL.md) → Docker Engine on **Ubuntu**; [docs/ON_PREM_LINUX_SERVER.md](../../../docs/ON_PREM_LINUX_SERVER.md); [scripts/linux/](../../../scripts/linux/).
- **Prevent**: New on-prem prod → Linux path only; Windows runbook deprecated.
- **Skill**: setup-docker-engine

---

### 2026-05-26 — Stability checklist + Linux cutover doc

- **Symptom**: Repeated `ERR_CONNECTION_RESET`; WSL Ubuntu **Stopped**; user asked about Docker Desktop.
- **Try**: Ad-hoc `docker compose up`, Docker Desktop on server.
- **Test**: `Monitor-OnPremWslStack.ps1`; `wsl -l -v` during failures.
- **Fix**: `Repair-OnPremVisa2026Stack.ps1` + `Register-Visa2026WslKeepAliveTask.ps1` (WslPersistent / Startup / KeepAlive). Do **not** use Docker Desktop on Server.
- **Prevent**: [docs/ON_PREM_STABILITY_AND_CUTOVER.md](../../../docs/ON_PREM_STABILITY_AND_CUTOVER.md) §1 checklist; plan Linux VM/droplet per §2 if WSL stays unstable.
- **Skill**: setup-docker-engine

---

### 2026-05-25 — App log `TaskCanceledException` on shutdown

- **Symptom**: `StopHost` + **Session terminated, killing shell** in app logs.
- **Try**: Debug app code first.
- **Test**: `wsl -l -v` when symptom appears.
- **Fix**: Fix WSL **Running** + restart stack.
- **Prevent**: Check WSL before blaming app (**E**).
- **Skill**: setup-docker-engine

---

### 2026-05-25 — Offline Docker (`Install-WslDockerEngine-Offline.ps1`)

- **Symptom**: `Deb folder not found: C:\WslDocker-Setup\debs`
- **Try**: Offline install without preparing debs.
- **Test**: Path missing on server.
- **Fix**: Build `debs` on internet PC per [reference-docker-offline-install.md](../../../scripts/legacy/on-prem-windows/reference-docker-offline-install.md).
- **Prevent**: Offline path only when WSL cannot reach `download.docker.com` (**A3**).
- **Skill**: setup-docker-engine

---

### 2026-08-04 — Docker Desktop on `10.100.128.25` (IIS removed, port remap)

- **Symptom**: Officers stuck on splash; hybrid IIS + Docker Desktop; staging on wrong port `:8081`; WSL Ubuntu **Stopped** (missing `ext4.vhdx`).
- **Try**: `Remove-Visa2026IisDeployment.ps1`; `Repair-OnPremDockerDesktopStack.ps1`; prod `restart app` without postgres.
- **Test**: `http://10.100.128.25/LoginPage` + `:8080/LoginPage` → **200**; IIS sites removed; WSL keepalive tasks disabled.
- **Fix**: IIS slots removed; staging `APP_PORT=8080`; prod **SQL-first** `compose up -d postgres` then `app`; officer notice `C:\visa2026\OFFICER_URLS.txt`.
- **Prevent**: Do not use Docker Desktop on Server long-term — plan Ubuntu + Engine ([ON_PREM_LINUX_SERVER.md](../../../docs/ON_PREM_LINUX_SERVER.md)). After Docker restart, never `restart app` alone — postgres first. MemoryMiB in `adm43418` `settings-store.json` may need interactive Docker Desktop quit to apply.
- **Skill**: setup-docker-engine

### 2026-09-23 — Prod pull on `10.100.128.26` (Ubuntu Engine)

- **Symptom**: Officer asked to deploy current repo (`1.0.0.778`) via Docker; host already had `visa2026-prod` up 6 weeks.
- **Try**: `docker compose -p visa2026-prod --env-file .env.prod pull app` then `up -d --no-deps app` from `/opt/visa2026-prod` (not `/opt/visa2026`). Did **not** run `remote-compose-sql-up.sh` (that script still starts SQL Server; this host uses Postgres).
- **Test**: Hub `webapia/visa2026:latest` digest still `sha256:122cab1d...` (image created 2026-08-03). Compose left app Running (same image, no recreate). `http://10.100.128.26/LoginPage` **200**; postgres healthy. This workstation has no Docker / `gh`, so a new image cannot be built or published here.
- **Fix**: Pull/recreate completed; bits unchanged. To ship current HEAD, publish a new Hub tag (CI `workflow_dispatch`) or `docker build` on the server, then pull/recreate.
- **Prevent**: Inventory compose root (`/opt/visa2026-prod`) and image digest before promising a version bump. Do not overwrite Postgres volumes.
- **Skill**: setup-docker-engine

### 2026-09-23 — Hub latest recreate on `10.100.128.26` (Postgres stay-up)

- **Symptom**: New `webapia/visa2026:latest` published to Docker Hub; officers needed the new bits on Ubuntu prod without touching Postgres or `10.100.128.25`.
- **Try**: From `/opt/visa2026-prod`: `docker compose -p visa2026-prod --env-file .env.prod pull app` then `up -d --force-recreate --no-deps app`. Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:de6f0e969aad...` Created `2026-09-23T05:14Z` (replaces Aug 3 `122cab1d`). Postgres stayed **healthy**. After recreate, LoginPage failed for ~5+ min while `ApplicationProfileSeedGate` healed (`approval-leg` scanned=4770; `instance organization FKs` filled=12311); app ~80–99% CPU. Then `http://127.0.0.1/LoginPage` and LAN `http://10.100.128.26/LoginPage` → **200**.
- **Fix**: Wait for seed-gate logs after recreate; do not treat high CPU / missing `Now listening` as a hang while heals are still logging. Recreate **app only**.
- **Prevent**: After Hub publish, pull+`--force-recreate --no-deps app`. Expect several minutes of seed heals on a large existing Postgres. Leave `FORCE_XAF` off unless schema drift is confirmed.
- **Skill**: setup-docker-engine
### 2026-09-23 — Hub latest recreate again on `10.100.128.26` (APP_Profile hide ship)

- **Symptom**: New Hub `webapia/visa2026:latest` after person-child DetailView hide; deploy to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26` / `id_ed25519_visa_onprem_26`. From `/opt/visa2026-prod`: `docker compose -p visa2026-prod --env-file .env.prod -f docker-compose.prod.yml -f docker-compose.restart.override.yml pull app` then `up -d --force-recreate --no-deps app`. Did **not** run `remote-compose-sql-up.sh`. Plain compose without `-f` fails (`no configuration file provided`).
- **Test**: Image `sha256:f5d7f47c144e` Created `2026-09-23T08:18Z` (replaces morning `642d9ed9`). Postgres stayed **healthy**. Seed gates quick (approval-leg scanned=4826 assigned=0; org FKs filled=0). `http://127.0.0.1/LoginPage` and LAN `http://10.100.128.26/LoginPage` → **200**.
- **Fix**: Always pass both compose `-f` files on this host. Recreate **app only**.
- **Prevent**: Inventory digest before/after pull. Leave Postgres alone. Expect seed heals only if first recreate of the day on large DB.
- **Skill**: setup-docker-engine
### 2026-09-23 — Hub latest recreate on `10.100.128.26` (lookup heal `1.0.0.787`)

- **Symptom**: Deploy Docker Hub `webapia/visa2026:latest` (commit `4cdbc04a`, assembly `1.0.0.787`) to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: `docker compose -p visa2026-prod --env-file .env.prod -f docker-compose.prod.yml -f docker-compose.restart.override.yml pull app` then `up -d --force-recreate --no-deps app`. Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:74280d2c51c4` Created `2026-09-23T11:00:13Z` (replaces `c961361406b7` `09:27Z`). Postgres stayed **healthy** (Up 6 weeks). Seed gates finished quickly (profile updated=36; approval-leg scanned=4826 assigned=0). Host and LAN `http://10.100.128.26/LoginPage` → **200** on the third poll (~45s).
- **Fix**: Pull + `--force-recreate --no-deps app` with both compose files. Recreate **app only**.
- **Prevent**: Confirm digest changed before calling the deploy done. Leave Postgres volume alone.
- **Skill**: setup-docker-engine

### 2026-09-24 — Yellow-marks Azure key on `10.100.128.26` (placeholder)

- **Symptom**: `TEMPLATE_AI_SCAN_AZURE_OPENAI_API_KEY` exists only as a Windows user variable. Prod image is `ASPNETCORE_ENVIRONMENT=Production` (`TemplateAiScan` disabled, `Provider=None`). `docker-compose.prod.yml` does not pass the key into the app.
- **Try**: SSH `visa2026-onprem-26`. Append placeholder `REPLACE_WITH_REAL_AZURE_KEY` to `/opt/visa2026-prod/.env.prod` (mode 600). Add server-only `docker-compose.scan-ai.override.yml` (key + `TemplateAiScan__Enabled` / `ShowInstanceEntry` / `Provider=AzureOpenAI` / endpoint `visa2026-openai` / deployment `gpt-4.1-mini`). Recreate **app only** with all three `-f` files. Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Container env `key_len=27`, `provider=AzureOpenAI`, `enabled=true`, `deployment=gpt-4.1-mini`. Postgres stayed **healthy** (Up 6 weeks). Host `http://127.0.0.1/LoginPage` → **200** on poll 4.
- **Fix**: Keep the scan override in the compose `-f` chain. After replacing the placeholder in `.env.prod`, recreate **app only** again or the running process keeps the dummy.
- **Prevent**: Do not put the real key in git or in `docker-compose.prod.yml`. Future pull/recreate must include `docker-compose.scan-ai.override.yml` or the key and Azure flags drop off.
- **Skill**: setup-docker-engine

### 2026-09-24 — Real yellow-marks key recreate on `10.100.128.26`

- **Symptom**: Officer replaced `REPLACE_WITH_REAL_AZURE_KEY` in `/opt/visa2026-prod/.env.prod`. Running app still had the placeholder until recreate.
- **Try**: Same three `-f` files, `up -d --force-recreate --no-deps app`. Did **not** touch Postgres. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Container `key_len=84` (placeholder was 27). `provider=AzureOpenAI`, `deployment=gpt-4.1-mini`. Postgres stayed **healthy**. Host `http://127.0.0.1/LoginPage` → **200** on poll 4.
- **Fix**: Recreate **app only** after any `.env.prod` key edit. `docker restart` does not reload the key.
- **Prevent**: Keep `docker-compose.scan-ai.override.yml` in the `-f` chain.
- **Skill**: setup-docker-engine
### 2026-09-24 — Hub latest recreate on `10.100.128.26`

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: `docker compose -p visa2026-prod --env-file .env.prod -f docker-compose.prod.yml -f docker-compose.restart.override.yml -f docker-compose.scan-ai.override.yml pull app` then `up -d --force-recreate --no-deps app`. Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:bd0e1d7c90db` Created `2026-09-24T07:10:40Z` (replaces `74280d2c51c4` `2026-09-23T10:49Z`). Postgres stayed **healthy** (Up 6 weeks). Seed gates quick (profile updated=36; approval-leg scanned=4829 assigned=0). Host poll 3 and LAN `http://10.100.128.26/LoginPage` → **200**. Scan override still on (`TemplateAiScan__Provider=AzureOpenAI`, `Enabled=true`).
- **Fix**: Pull + `--force-recreate --no-deps app` with all three compose `-f` files. Recreate **app only**.
- **Prevent**: Keep `docker-compose.scan-ai.override.yml` in the `-f` chain or Azure scan flags drop off. Leave Postgres alone.
- **Skill**: setup-docker-engine

### 2026-09-26 — Hub latest recreate on `10.100.128.26` (`1.0.0.801`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: `docker compose -p visa2026-prod --env-file .env.prod -f docker-compose.prod.yml -f docker-compose.restart.override.yml -f docker-compose.scan-ai.override.yml pull app` then `up -d --force-recreate --no-deps app`. Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:e504327a1ca2` Created `2026-09-25T13:21:50Z` (replaces `bd0e1d7c90db` `2026-09-24T07:10Z`). Module assembly `1.0.0.801`. Postgres stayed **healthy** (Up 7 weeks). Seed gates quick (profile updated=36; approval-leg scanned=4829 assigned=0). Host poll 2 and LAN `http://10.100.128.26/LoginPage` → **200**. Scan override still on (`TemplateAiScan__Provider=AzureOpenAI`, `Enabled=true`).
- **Fix**: Pull + `--force-recreate --no-deps app` with all three compose `-f` files. Recreate **app only**.
- **Prevent**: Keep `docker-compose.scan-ai.override.yml` in the `-f` chain. Leave Postgres alone.
- **Skill**: setup-docker-engine

### 2026-09-26 — Hub latest recreate on `10.100.128.26` staging (`1.0.0.801`)

- **Symptom**: Deploy the same Docker Hub `webapia/visa2026:latest` to the staging stack on the Ubuntu host. Staging app was not running; postgres had been up 7 weeks.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-staging`: `docker compose -p visa2026-staging --env-file .env.prod -f docker-compose.prod.yml -f docker-compose.restart.override.yml pull app` then `up -d --force-recreate --no-deps app`. Two compose files only (no scan override on this stack). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:e504327a1ca2` (same as prod). Postgres stayed **healthy** on `127.0.0.1:5433`. Seed heals were heavy (profile created=36; approval-leg scanned=4770 names=4770; org FKs filled=12311) so LoginPage stayed closed for several minutes. Then `http://127.0.0.1:8080/LoginPage` → **200**.
- **Fix**: Pull + `--force-recreate --no-deps app`. Recreate **app only**. Wait out seed heals before treating connection refused as a failed deploy.
- **Prevent**: Staging compose root is `/opt/visa2026-staging`, project `visa2026-staging`, `APP_PORT=8080`. Do not add the prod scan override here.
- **Skill**: setup-docker-engine

### 2026-09-26 — Hub latest recreate on `10.100.128.26` prod and staging (`1.0.0.802`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod and staging.
- **Try**: SSH `visa2026-onprem-26`. Prod `/opt/visa2026-prod` with three `-f` files (including scan override): `pull app` then `up -d --force-recreate --no-deps app`. Staging `/opt/visa2026-staging` with two `-f` files, same recreate. Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:920dfd792f4f` Created `2026-09-26T04:39:54Z` (replaces `e504327a1ca2`). Module assembly `1.0.0.802`. Both postgres containers stayed **healthy**. Prod `http://10.100.128.26/LoginPage` → **200** on poll 3. Staging `:8080` → **200** on poll 1. Prod scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **app only** on each stack.
- **Prevent**: Keep the prod scan override in the prod `-f` chain. Leave both Postgres volumes alone.
- **Skill**: setup-docker-engine

### 2026-09-30 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.812`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod. Staging import was in progress, so staging stayed on the previous image.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** touch `/opt/visa2026-staging`. Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:6baa25f07310` Created `2026-09-30T08:57:17Z` (replaces `76b6c410f279`). Module assembly `1.0.0.812`. Prod postgres stayed **healthy**. `http://10.100.128.26/LoginPage` → **200** on poll 3. Scan override still on (`AzureOpenAI` / `true`). Staging app still `76b6c410f279`.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app or write to `visa2026_staging`.
- **Skill**: setup-docker-engine

### 2026-10-02 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.819`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** touch `/opt/visa2026-staging`. Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:caca2808e51a` Created `2026-10-01T11:27:01Z` (replaces `6baa25f07310` `2026-09-30T08:57Z`). Module assembly `1.0.0.819`. Prod postgres stayed **healthy** (Up 8 weeks). Seed gates quick (profile updated=36; approval-leg scanned=4832 assigned=0; org FKs filled=0). Host poll 2 and LAN `http://10.100.128.26/LoginPage` → **200**. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine

### 2026-10-02 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.821`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** touch `/opt/visa2026-staging`. Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:2904101eab3f` Created `2026-10-02T07:11:44Z` (replaces `caca2808e51a` `2026-10-01T11:27Z`). Module assembly `1.0.0.821`. Prod postgres stayed **healthy** (Up 8 weeks). Seed gates quick (profile updated=36; approval-leg scanned=4832 assigned=0; org FKs filled=0). Host poll 3 and LAN `http://10.100.128.26/LoginPage` → **200**. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine

### 2026-10-03 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.823`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** touch `/opt/visa2026-staging`. Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:c4af8e1c3f23` Created `2026-10-03T05:17:02Z` (replaces `2904101eab3f` `2026-10-02T07:11Z`). Module assembly `1.0.0.823`. Prod postgres stayed **healthy** (Up 8 weeks). Seed gates quick (profile updated=36; approval-leg scanned=4833 assigned=0; org FKs filled=0). Host poll 3 and LAN `http://10.100.128.26/LoginPage` → **200**. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine

### 2026-10-05 — Hub latest recreate on `10.100.128.26` staging only (`1.0.0.826`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu staging. Staging app had been pinned to digest `76b6c410f279` for 9 days.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-staging`: two `-f` files (no scan override), `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate `visa2026-prod-app-1` (still Created `2026-10-03T05:26:10Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:52a9db59a2bb` Created `2026-10-05T10:23:53Z` (replaces staging `76b6c410f279`). Module assembly `1.0.0.826`. Staging postgres stayed **healthy** (Up 2 months, `127.0.0.1:5433`). Seed gates: profile updated=36; approval-leg scanned=4876 assigned=0 names=4876; org FKs filled=0. Host poll 4 and LAN `http://10.100.128.26:8080/LoginPage` → **200**.
- **Fix**: Recreate **staging app only**.
- **Prevent**: When the request names staging, do not recreate the prod app. The pull updates the shared `webapia/visa2026:latest` tag on disk; the running prod container stays on its old image until the next prod recreate.
- **Skill**: setup-docker-engine

### 2026-10-05 — Hub latest recreate on `10.100.128.26` staging only (`1.0.0.829`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu staging.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-staging`: two `-f` files (no scan override), `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate `visa2026-prod-app-1` (still Created `2026-10-03T05:26:10Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:2442442f7559` Created `2026-10-05T11:36:24Z` (replaces staging `52a9db59a2bb` `2026-10-05T10:23Z`). Module assembly `1.0.0.829`. Staging postgres stayed **healthy** (Up 2 months, `127.0.0.1:5433`). Seed gates quick (profile updated=36; approval-leg scanned=4876 assigned=0 names=0; org FKs filled=0). Host poll 3 and LAN `http://10.100.128.26:8080/LoginPage` → **200**.
- **Fix**: Recreate **staging app only**.
- **Prevent**: When the request names staging, do not recreate the prod app. The pull updates the shared `webapia/visa2026:latest` tag on disk; the running prod container stays on its old image until the next prod recreate.
- **Skill**: setup-docker-engine

### 2026-10-05 — Staging one-shot `FORCE_XAF_DB_UPDATE` on `10.100.128.26`

- **Symptom**: Officer asked to restart staging with `FORCE_XAF_DB_UPDATE` enabled.
- **Try**: Append `FORCE_XAF_DB_UPDATE=true` to `/opt/visa2026-staging/.env.prod`, then two `-f` files `up -d --force-recreate --no-deps app`. Did **not** touch prod. After the log line and LoginPage **200**, `sed` removed the line and recreated the staging app again.
- **Test**: Container env was `true` on the first recreate. Log: `DatabaseUpdateMode=UpdateDatabaseAlways`. Host poll 3 and LAN `:8080/LoginPage` → **200**. Postgres stayed **healthy**. After removal, container flag empty, poll 3 and LAN → **200**. Prod container still Created `2026-10-03T05:26:10Z`.
- **Fix**: One-shot flag, then unset (**C5**).
- **Prevent**: Do not leave `FORCE_XAF_DB_UPDATE` in staging `.env.prod`. Same image; this was a restart, not a new Hub pull.
- **Skill**: setup-docker-engine

### 2026-10-05 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.829`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod. Running prod was still the Oct 3 image `c4af8e1c3f23` (`1.0.0.823`); disk `latest` was already the staging image from earlier today.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` (already current) then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-05T11:50:41Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:2442442f7559` Created `2026-10-05T11:36:24Z` (replaces running `c4af8e1c3f23` `2026-10-03T05:17Z`). Module assembly `1.0.0.829`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=4837 assigned=0; org FKs filled=0). Host poll 3 and LAN `http://10.100.128.26/LoginPage` → **200**. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine

### 2026-10-07 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.831`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-05T11:50:41Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:f02fefbde252` Created `2026-10-07T04:26:23Z` (replaces `2442442f7559` `2026-10-05T11:36Z`). Module assembly `1.0.0.831`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=4837 assigned=0; org FKs filled=0). Host poll 3 and LAN `http://10.100.128.26/LoginPage` → **200**. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine

### 2026-10-07 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.834`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-05T11:50:41Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:9fa017e31a35` Created `2026-10-07T09:34:12Z` (replaces `f02fefbde252` `2026-10-07T04:26Z`). Module assembly `1.0.0.834`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=4837 assigned=0; org FKs filled=0). Host poll 3 and LAN `http://10.100.128.26/LoginPage` → **200**. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine

### 2026-10-07 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.837`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-05T11:50:41Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:9bcb5232a821` Created `2026-10-07T11:05:05Z` (replaces `9fa017e31a35` `2026-10-07T09:34Z`). Module assembly `1.0.0.837`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=4837 assigned=0; org FKs filled=0). Host poll 3 and LAN `http://10.100.128.26/LoginPage` → **200**. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine

### 2026-10-08 — Hub latest recreate on `10.100.128.26` staging only (`1.0.0.837`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu staging. Staging was still pinned to `2442442f7559` (`1.0.0.829`) from Oct 5.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-staging`: two `-f` files (no scan override), `pull app` (already current) then `up -d --force-recreate --no-deps app`. Did **not** recreate `visa2026-prod-app-1` (still Created `2026-10-07T11:12:54Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:9bcb5232a821` Created `2026-10-07T11:05:05Z` (replaces staging `2442442f7559`). Module assembly `1.0.0.837`. Staging postgres stayed **healthy** (Up 2 months, `127.0.0.1:5433`). Seed gates quick (profile updated=36; approval-leg scanned=4877 assigned=0 names=0; org FKs filled=0). Host poll 3 and LAN `http://10.100.128.26:8080/LoginPage` → **200**.
- **Fix**: Recreate **staging app only**.
- **Prevent**: When the request names staging, do not recreate the prod app. Hub had nothing newer than the image already on disk from the Oct 7 prod pull.
- **Skill**: setup-docker-engine

### 2026-10-08 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.839`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:6b147e65b14d` Created `2026-10-08T12:34:58Z` (replaces `9bcb5232a821` `2026-10-07T11:05Z`). Module assembly `1.0.0.839`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=4838 assigned=0; org FKs filled=0). Host poll 3 and LAN `http://10.100.128.26/LoginPage` → **200**. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. The pull updates the shared `webapia/visa2026:latest` tag on disk; the running staging container stays on `9bcb5232a821` until the next staging recreate.
- **Skill**: setup-docker-engine

### 2026-10-09 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.842`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:b4cbd44404a4` Created `2026-10-09T08:50:44Z` (replaces `6b147e65b14d` `2026-10-08T12:34Z`). Module assembly `1.0.0.842`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=2 assigned=0; org FKs filled=0). Host poll 2 and LAN `http://10.100.128.26/LoginPage` → **200**. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on `9bcb5232a821` until the next staging recreate.
- **Skill**: setup-docker-engine

### 2026-10-09 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.845`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:fcce5fecdf1f` Created `2026-10-09T10:32:12Z` (replaces `b4cbd44404a4` `2026-10-09T08:50Z`). Module assembly `1.0.0.845`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=2 assigned=0; org FKs filled=0). Host poll 2 and LAN `http://10.100.128.26/LoginPage` → **200**. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on `9bcb5232a821` until the next staging recreate.
- **Skill**: setup-docker-engine

### 2026-10-12 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.850`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:700d58403ff0` Created `2026-10-10T10:52:47Z` (replaces `fcce5fecdf1f` `2026-10-09T10:32Z`). Module assembly `1.0.0.850`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=3 assigned=0; org FKs filled=0). Host poll 2 and LAN `http://10.100.128.26/LoginPage` → **200**. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. Hub had nothing newer than Saturday's image. The pull updates the shared `latest` tag; the running staging container stays on `9bcb5232a821` until the next staging recreate.
- **Skill**: setup-docker-engine

### 2026-10-13 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.852`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:eeb1c92f4ce7` Created `2026-10-13T09:45:51Z` (replaces `700d58403ff0` `2026-10-10T10:52Z`). Module assembly `1.0.0.852`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=25 assigned=0; org FKs filled=0). Host poll 2 and LAN `http://10.100.128.26/LoginPage` → **200**. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on `9bcb5232a821` until the next staging recreate.
- **Skill**: setup-docker-engine

### 2026-10-13 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.854`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:2eaa75df727c` Created `2026-10-13T11:39:16Z` (replaces `eeb1c92f4ce7` `2026-10-13T09:45Z`). Module assembly `1.0.0.854`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=25 assigned=0; org FKs filled=0). Host poll 2 and LAN `http://10.100.128.26/LoginPage` → **200**. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on `9bcb5232a821` until the next staging recreate.
- **Skill**: setup-docker-engine

### 2026-10-14 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.856`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:bf140267c882` Created `2026-10-14T06:39:41Z` (replaces `2eaa75df727c` `2026-10-13T11:39Z`). Module assembly `1.0.0.856`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=25 assigned=0; org FKs filled=0). Host poll 2 and LAN `http://10.100.128.26/LoginPage` → **200**. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on `9bcb5232a821` until the next staging recreate.
- **Skill**: setup-docker-engine

### 2026-10-14 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.858`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:c33bb87f459f` Created `2026-10-14T09:25:38Z` (replaces `bf140267c882` `2026-10-14T06:39Z`). Module assembly `1.0.0.858`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=25 assigned=0; org FKs filled=0). Host poll 2 and LAN `http://10.100.128.26/LoginPage` → **200**. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on `9bcb5232a821` until the next staging recreate.
- **Skill**: setup-docker-engine

### 2026-10-15 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.861`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:6624f298ff94` Created `2026-10-15T05:42:36Z` (replaces `c33bb87f459f` `2026-10-14T09:25Z`). Module assembly `1.0.0.861`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=38 assigned=0; org FKs filled=0). Host poll 2 and LAN `http://10.100.128.26/LoginPage` → **200**. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on `9bcb5232a821` until the next staging recreate.
- **Skill**: setup-docker-engine

### 2026-10-15 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.863`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:17bdacf9285d` Created `2026-10-15T11:15:20Z` (replaces `6624f298ff94` `2026-10-15T05:42Z`). Module assembly `1.0.0.863`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=39 assigned=0; org FKs filled=0). Host poll 2 and LAN `http://10.100.128.26/LoginPage` → **200**. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on `9bcb5232a821` until the next staging recreate.
- **Skill**: setup-docker-engine

### 2026-10-17 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.870`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:2f2b1bcabecb` Created `2026-10-17T07:29:57Z` (replaces `17bdacf9285d` `2026-10-15T11:15Z`). Module assembly `1.0.0.870`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=41 assigned=0; org FKs filled=0). Host poll 2 and LAN `http://10.100.128.26/LoginPage` → **200**. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on `9bcb5232a821` until the next staging recreate.
- **Skill**: setup-docker-engine

### 2026-10-19 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.876`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:caa1a073cb98` Created `2026-10-17T13:01:54Z` (replaces `2f2b1bcabecb` `2026-10-17T07:29Z`). Module assembly `1.0.0.876`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=42 assigned=0; org FKs filled=0). Host poll 2 and LAN `http://10.100.128.26/LoginPage` → **200**. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. Hub had nothing newer than Saturday afternoon. The pull updates the shared `latest` tag; the running staging container stays on `9bcb5232a821` until the next staging recreate.
- **Skill**: setup-docker-engine

### 2026-10-20 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.880`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:0b58485c1c49` Created `2026-10-20T06:19:35Z` (replaces `caa1a073cb98` `2026-10-17T13:01Z`). Module assembly `1.0.0.880`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=42 assigned=0; org FKs filled=0). Host poll 3 and LAN `http://10.100.128.26/LoginPage` → **200**. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on `9bcb5232a821` until the next staging recreate.
- **Skill**: setup-docker-engine

### 2026-10-21 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.886`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:bab5d6e673da` Created `2026-10-21T10:47:05Z` (replaces `0b58485c1c49` `2026-10-20T06:19Z`). Module assembly `1.0.0.886`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=49 assigned=0; org FKs filled=0). Host poll 3 and LAN `http://10.100.128.26/LoginPage` → **200**. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on `9bcb5232a821` until the next staging recreate.
- **Skill**: setup-docker-engine

### 2026-10-22 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.887`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:c56a3a4b5a54` Created `2026-10-22T06:25:59Z` (replaces `bab5d6e673da` `2026-10-21T10:47Z`). Module assembly `1.0.0.887`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=51 assigned=0; org FKs filled=0). Host poll 2 and LAN `http://10.100.128.26/LoginPage` → **200**. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on `9bcb5232a821` until the next staging recreate.
- **Skill**: setup-docker-engine

### 2026-10-22 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.890`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:84b9d99a01fd` Created `2026-10-22T12:15:03Z` (replaces `c56a3a4b5a54` `2026-10-22T06:25Z`). Module assembly `1.0.0.890`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=54 assigned=0; org FKs filled=0). Host poll 2 and LAN `http://10.100.128.26/LoginPage` → **200**. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on `9bcb5232a821` until the next staging recreate.
- **Skill**: setup-docker-engine

### 2026-10-23 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.893`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:a7f764fe872e` Created `2026-10-23T10:56:58Z` (replaces `84b9d99a01fd` `2026-10-22T12:15Z`). Module assembly `1.0.0.893`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=57 assigned=0; org FKs filled=0). Host poll 3 and LAN `http://10.100.128.26/LoginPage` → **200**. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on `9bcb5232a821` until the next staging recreate.
- **Skill**: setup-docker-engine

### 2026-10-24 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.895`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:384dd68796b8` Created `2026-10-24T05:42:33Z` (replaces `a7f764fe872e` `2026-10-23T10:56Z`). Module assembly `1.0.0.895`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=59 assigned=0; org FKs filled=0). Host poll 3 and LAN `http://10.100.128.26/LoginPage` → **200**. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on `9bcb5232a821` until the next staging recreate.
- **Skill**: setup-docker-engine

### 2026-10-26 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.900`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:578830cb34c2` Created `2026-10-26T11:53:57Z` (replaces `384dd68796b8` `2026-10-24T05:42Z`). Module assembly `1.0.0.900`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=61 assigned=0; org FKs filled=0). Host poll 2 and LAN `http://10.100.128.26/LoginPage` → **200**. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on `9bcb5232a821` until the next staging recreate.
- **Skill**: setup-docker-engine

### 2026-10-27 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.902`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:18d62042531b` Created `2026-10-27T07:08:24Z` (replaces `578830cb34c2` `2026-10-26T11:53Z`). Module assembly `1.0.0.902`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=62 assigned=0; org FKs filled=0). Host poll 3 and LAN `http://10.100.128.26/LoginPage` → **200**. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on `9bcb5232a821` until the next staging recreate.
- **Skill**: setup-docker-engine

### 2026-10-27 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.906`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:5c7382b9b78f` Created `2026-10-27T08:31:38Z` (replaces `18d62042531b` `2026-10-27T07:08Z`). Module assembly `1.0.0.906`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=65 assigned=0; org FKs filled=0). Host poll 3 and LAN `http://10.100.128.26/LoginPage` → **200**. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on `9bcb5232a821` until the next staging recreate.
- **Skill**: setup-docker-engine

### 2026-10-27 — Prod rollback after `1.0.0.906` Blazor circuit crash (`EmailDocumentCopiesDialogHost`)

- **Symptom**: After Hub deploy of `1.0.0.906`, officers saw Blazor **Application Error** at `http://10.100.128.26/` (LoginPage still 200). Container stayed Up.
- **Try**: `docker logs` showed repeated `ValueManagerContext.Storage is null` from `EmailDocumentCopiesDialogHost.OnInitialized` → `SecuritySystem.CurrentUserId` (root `_Host` component also runs on login). Pulled previous digest `sha256:18d62042531b` (`1.0.0.902`), `docker tag … webapia/visa2026:latest`, then `up -d --force-recreate --no-deps app` with the three prod `-f` files.
- **Test**: Module `1.0.0.902`, host/LAN LoginPage **200**, no `ValueManagerContext` / `CircuitHost` failures in new logs. Staging untouched.
- **Fix**: Rollback prod app to morning image. Workspace already uses `ISecurityStrategyBase` via `EnsureOfficerContext()` (no `SecuritySystem` in `OnInitialized`); do **not** redeploy Hub `latest` until a build that includes that fix is published.
- **Prevent**: Root `_Host` dialog hosts must not call `SecuritySystem` during init. After a bad Hub `latest` pull, recover with `docker pull …@sha256:<previous>` + retag `:latest` + recreate app only.
- **Skill**: setup-docker-engine

### 2026-10-27 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.908`, post-906 fix)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod after morning rollback from bad `1.0.0.906`.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Confirmed digest `39094290b90b` ≠ bad `5c7382b9b78f`. Did **not** recreate staging. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:39094290b90b` Created `2026-10-27T11:20:33Z` (replaces rolled-back `18d62042531b` `1.0.0.902`). Module assembly `1.0.0.908`. Prod postgres **healthy**. Seed gates quick (profile updated=36; approval-leg scanned=66 assigned=0; org FKs filled=0). Host poll 3 and LAN LoginPage → **200**. No `ValueManagerContext` / `CircuitHost` lines after recreate. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only** onto fixed Hub build.
- **Prevent**: After a known-bad Hub image, verify the new digest/created time before recreate and grep logs for `ValueManagerContext` before calling the deploy done.
- **Skill**: setup-docker-engine

### 2026-10-27 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.911`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:fbb676737b98` Created `2026-10-27T12:07:55Z` (replaces `39094290b90b` `2026-10-27T11:20Z`). Module assembly `1.0.0.911`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=66 assigned=0; org FKs filled=0). Host poll 3 and LAN `http://10.100.128.26/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on `9bcb5232a821` until the next staging recreate.
- **Skill**: setup-docker-engine

### 2026-10-28 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.913`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:e06bce8ba8f4` Created `2026-10-28T04:46:39Z` (replaces `fbb676737b98` `2026-10-27T12:07Z`). Module assembly `1.0.0.913`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=65 assigned=0; org FKs filled=0). Host poll 2 and LAN `http://10.100.128.26/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on `9bcb5232a821` until the next staging recreate.
- **Skill**: setup-docker-engine

### 2026-10-28 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.917`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:cfa61c206938` Created `2026-10-28T06:12:07Z` (replaces `e06bce8ba8f4` `2026-10-28T04:46Z`). Module assembly `1.0.0.917`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=65 assigned=0; org FKs filled=0). Host poll 3 and LAN `http://10.100.128.26/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on `9bcb5232a821` until the next staging recreate.
- **Skill**: setup-docker-engine

### 2026-10-28 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.919`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod (resume after interrupted pull).
- **Try**: SSH `visa2026-onprem-26`. Hub pull had already advanced local `latest` to `sha256:fce3b45a72c2`. From `/opt/visa2026-prod`: three `-f` files including scan override, `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:fce3b45a72c2` Created `2026-10-28T12:19:33Z` (replaces `cfa61c206938` `2026-10-28T06:12Z`). Module assembly `1.0.0.919`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=68 assigned=0; org FKs filled=0). Host poll 2 and LAN `http://10.100.128.26/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on `9bcb5232a821` until the next staging recreate.
- **Skill**: setup-docker-engine

### 2026-10-29 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.922`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:d7da9d174f0e` Created `2026-10-29T07:47:01Z` (replaces `fce3b45a72c2` `2026-10-28T12:19Z`). Module assembly `1.0.0.922`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=68 assigned=0; org FKs filled=0). Host poll 2 and LAN `http://10.100.128.26/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on `9bcb5232a821` until the next staging recreate.
- **Skill**: setup-docker-engine

### 2026-10-29 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.927`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:966b5991c6bf` Created `2026-10-29T10:53:20Z` (replaces `d7da9d174f0e` `2026-10-29T07:47Z`). Module assembly `1.0.0.927`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=69 assigned=0; org FKs filled=0). Host poll 3 and LAN `http://10.100.128.26/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on `9bcb5232a821` until the next staging recreate.
- **Skill**: setup-docker-engine

### 2026-10-30 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.935`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod (earlier same-day pulls failed with `connection reset by peer` to registry-1.docker.io).
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:627c99c00585` Created `2026-10-30T12:31:44Z` (replaces `966b5991c6bf` `2026-10-29T10:53Z`). Module assembly `1.0.0.935`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=74 assigned=0; org FKs filled=0). Host poll 3 and LAN `http://10.100.128.26/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only** once Hub was reachable again.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. On Hub `connection reset by peer`, leave the running app alone and retry the pull later — do not force-recreate onto the old tag.
- **Skill**: setup-docker-engine

### 2026-10-31 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.936`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:2640f05957dc` Created `2026-10-30T13:25:48Z` (replaces `627c99c00585` `2026-10-30T12:31Z`). Module assembly `1.0.0.936`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=74 assigned=0; org FKs filled=0). Host poll 2 and LAN `http://10.100.128.26/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on `9bcb5232a821` until the next staging recreate.
- **Skill**: setup-docker-engine

### 2026-10-31 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.939`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:cdbc16ab8f00` Created `2026-10-31T05:23:46Z` (replaces `2640f05957dc` `2026-10-30T13:25Z`). Module assembly `1.0.0.939`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=74 assigned=0; org FKs filled=0). Host poll 3 and LAN `http://10.100.128.26/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on `9bcb5232a821` until the next staging recreate.
- **Skill**: setup-docker-engine

### 2026-10-31 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.945`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:9ad39d7bfefc` Created `2026-10-31T09:33:05Z` (replaces `cdbc16ab8f00` `2026-10-31T05:23Z`). Module assembly `1.0.0.945`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=75 assigned=0; org FKs filled=0). Host poll 3 and LAN `http://10.100.128.26/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on `9bcb5232a821` until the next staging recreate.
- **Skill**: setup-docker-engine

### 2026-10-31 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.950`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:93f7d09a5fdc` Created `2026-10-31T10:49:06Z` (replaces `9ad39d7bfefc` `2026-10-31T09:33Z`). Module assembly `1.0.0.950`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=75 assigned=0; org FKs filled=0). Host poll 3 and LAN `http://10.100.128.26/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on `9bcb5232a821` until the next staging recreate.
- **Skill**: setup-docker-engine

### 2026-11-02 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.958`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:cba2de1b6b57` Created `2026-11-02T08:21:58Z` (replaces `93f7d09a5fdc` `2026-10-31T10:49Z`). Module assembly `1.0.0.958`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=75 assigned=0; org FKs filled=0). Host poll 3 and LAN `http://10.100.128.26/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on `9bcb5232a821` until the next staging recreate.
- **Skill**: setup-docker-engine

### 2026-11-03 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.963`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:09e54013dd1e` Created `2026-11-03T04:09:51Z` (replaces `cba2de1b6b57` `2026-11-02T08:21Z`). Module assembly `1.0.0.963`. Prod postgres stayed **healthy** (Up 2 months). Seed gates quick (profile updated=36; approval-leg scanned=75 assigned=0; org FKs filled=0). Host poll 3 and LAN `http://10.100.128.26/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`).
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on `9bcb5232a821` until the next staging recreate.
- **Skill**: setup-docker-engine
### 2026-11-03 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.967`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:2bfc3078f9c9` Created `2026-11-03T07:17:48Z` (replaces `09e54013dd1e` `2026-11-03T04:09Z`). Module assembly `1.0.0.967` (ignore DLL noise `1.0.0.2013`). Prod postgres stayed **healthy** (Created `2026-08-06`, Up 2 months). Seed gates quick (profile updated=36; org created=0; UserReportTemplateSeedGate skipped SeedEmbeddedTemplatesEnabled=false). Host poll 1 and LAN `http://10.100.128.26:8080/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`). `FORCE_XAF_DB_UPDATE` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on Created `2026-10-08T05:34:08Z` until the next staging recreate. Prefer host-side `docker cp` + Python regex for Module.dll version when container lacks `strings`/busybox `grep -ao`.
- **Skill**: setup-docker-engine
### 2026-11-04 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.972`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:0ac85532b12a` Created `2026-11-04T06:19:14Z` (replaces `2bfc3078f9c9` `2026-11-03T07:17Z`). Module assembly `1.0.0.972` (ignore DLL noise `1.0.0.2013`). Prod postgres stayed **healthy** (Created `2026-08-06`, Up 2 months). Seed gates: profile created=1 updated=36; shelf shelvesCreated=1 profilesAssigned=1; UserReportTemplateSeedGate skipped. Host poll 1 and LAN `http://10.100.128.26:8080/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`). `FORCE_XAF_DB_UPDATE` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on Created `2026-10-08T05:34:08Z` until the next staging recreate.
- **Skill**: setup-docker-engine
### 2026-11-04 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.975`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:6ffa377d26d0` Created `2026-11-04T08:46:20Z` (replaces `0ac85532b12a` `2026-11-04T06:19Z`). Module assembly `1.0.0.975` (ignore DLL noise `1.0.0.2013`). Prod postgres stayed **healthy** (Created `2026-08-06`, Up 2 months). Seed gates: profile created=0 updated=37; shelf shelvesCreated=0; UserReportTemplateSeedGate skipped. Host poll 1 and LAN `http://10.100.128.26:8080/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`). `FORCE_XAF_DB_UPDATE` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on Created `2026-10-08T05:34:08Z` until the next staging recreate.
- **Skill**: setup-docker-engine
### 2026-11-05 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.983`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:fac1b1775c22` Created `2026-11-05T09:29:28Z` (replaces `6ffa377d26d0` `2026-11-04T08:46Z`). Module assembly `1.0.0.983` (ignore DLL noise `1.0.0.2013`). Prod postgres stayed **healthy** (Created `2026-08-06`, Up 2 months). Seed gates: profile created=0 updated=37; shelf shelvesCreated=0; UserReportTemplateSeedGate skipped. Host poll 1 and LAN `http://10.100.128.26:8080/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`). `FORCE_XAF_DB_UPDATE` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on Created `2026-10-08T05:34:08Z` until the next staging recreate.
- **Skill**: setup-docker-engine
### 2026-11-06 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.987`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:35ad820831dd` Created `2026-11-06T09:53:38Z` (replaces `fac1b1775c22` `2026-11-05T09:29Z`). Module assembly `1.0.0.987` (ignore DLL noise `1.0.0.2013`). Prod postgres stayed **healthy** (Created `2026-08-06`, Up 2 months). Seed gates: profile created=0 updated=35; shelf shelvesCreated=0; UserReportTemplateSeedGate skipped. Host poll 1 and LAN `http://10.100.128.26:8080/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`). `FORCE_XAF_DB_UPDATE` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on Created `2026-10-08T05:34:08Z` until the next staging recreate.
- **Skill**: setup-docker-engine
### 2026-11-06 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.990`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:a53bbbc5f4a4` Created `2026-11-06T11:12:40Z` (replaces `35ad820831dd` `2026-11-06T09:53Z`). Module assembly `1.0.0.990` (ignore DLL noise `1.0.0.2013`). Prod postgres stayed **healthy** (Created `2026-08-06`, Up 2 months). Seed gates: profile created=0 updated=35; shelf shelvesCreated=0; UserReportTemplateSeedGate skipped. Host poll 1 and LAN `http://10.100.128.26:8080/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`). `FORCE_XAF_DB_UPDATE` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on Created `2026-10-08T05:34:08Z` until the next staging recreate.
- **Skill**: setup-docker-engine
### 2026-11-06 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.992`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:a2db6ec58944` Created `2026-11-06T12:41:09Z` (replaces `a53bbbc5f4a4` `2026-11-06T11:12Z`). Module assembly `1.0.0.992` (ignore DLL noise `1.0.0.2013`). Prod postgres stayed **healthy** (Created `2026-08-06`, Up 2 months). Seed gates: profile created=0 updated=35; shelf shelvesCreated=0; UserReportTemplateSeedGate skipped. Host poll 1 and LAN `http://10.100.128.26:8080/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`). `FORCE_XAF_DB_UPDATE` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on Created `2026-10-08T05:34:08Z` until the next staging recreate.
- **Skill**: setup-docker-engine
### 2026-11-07 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.996`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:17cb80d68258` Created `2026-11-07T08:49:00Z` (replaces `a2db6ec58944` `2026-11-06T12:41Z`). Module assembly `1.0.0.996` (ignore DLL noise `1.0.0.2013`). Prod postgres stayed **healthy** (Created `2026-08-06`, Up 2 months). Seed gates: profile created=0 updated=35; shelf shelvesCreated=0; UserReportTemplateSeedGate skipped. Host poll 1 and LAN `http://10.100.128.26:8080/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`). `FORCE_XAF_DB_UPDATE` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on Created `2026-10-08T05:34:08Z` until the next staging recreate.
- **Skill**: setup-docker-engine
### 2026-11-10 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1006`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`. Initial inventory SSH was slow (~7 min); later commands normal with `ServerAliveInterval=15`.
- **Test**: Image `sha256:98948cd381e4` Created `2026-11-10T10:01:22Z` (replaces `17cb80d68258` `2026-11-07T08:49Z`). Module assembly `1.0.0.1006` (ignore DLL noise `1.0.0.2013`). Prod postgres stayed **healthy** (Created `2026-08-06`, Up 3 months). Seed gates: profile created=0 updated=35; shelf shelvesCreated=0; UserReportTemplateSeedGate skipped. Host poll 1 and LAN `http://10.100.128.26:8080/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`). `FORCE_XAF_DB_UPDATE` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on Created `2026-10-08T05:34:08Z` until the next staging recreate.
- **Skill**: setup-docker-engine
### 2026-11-11 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1012`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:39dd9ec8ef7b` Created `2026-11-11T10:52:35Z` (replaces `98948cd381e4` `2026-11-10T10:01Z`). Module assembly `1.0.0.1012` (ignore DLL noise `1.0.0.2013`). Prod postgres stayed **healthy** (Created `2026-08-06`, Up 3 months). Seed gates: profile created=0 updated=35; shelf shelvesCreated=0; UserReportTemplateSeedGate skipped. Host poll 1 and LAN `http://10.100.128.26:8080/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`). `FORCE_XAF_DB_UPDATE` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on Created `2026-10-08T05:34:08Z` until the next staging recreate.
- **Skill**: setup-docker-engine
### 2026-11-12 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1016`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:ced494817a43` Created `2026-11-12T06:58:18Z` (replaces `39dd9ec8ef7b` `2026-11-11T10:52Z`). Module assembly `1.0.0.1016` (ignore DLL noise `1.0.0.2013`). Prod postgres stayed **healthy** (Created `2026-08-06`, Up 3 months). Seed gates: profile created=0 updated=35; shelf shelvesCreated=0; UserReportTemplateSeedGate skipped. Host poll 1 and LAN `http://10.100.128.26:8080/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`). `FORCE_XAF_DB_UPDATE` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on Created `2026-10-08T05:34:08Z` until the next staging recreate.
- **Skill**: setup-docker-engine
### 2026-11-12 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1020`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:3b060cc23ab6` Created `2026-11-12T10:09:30Z` (replaces `ced494817a43` `2026-11-12T06:58Z`). Module assembly `1.0.0.1020` (ignore DLL noise `1.0.0.2013`). Prod postgres stayed **healthy** (Created `2026-08-06`, Up 3 months). Seed gates: profile created=0 updated=35; shelf shelvesCreated=0; UserReportTemplateSeedGate skipped. Host poll 1 and LAN `http://10.100.128.26:8080/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`). `FORCE_XAF_DB_UPDATE` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on Created `2026-10-08T05:34:08Z` until the next staging recreate.
- **Skill**: setup-docker-engine
### 2026-11-12 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1028`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:169e834a47ed` Created `2026-11-12T12:23:19Z` (replaces `3b060cc23ab6` `2026-11-12T10:09Z`). Module assembly `1.0.0.1028` (ignore DLL noise `1.0.0.2013`). Prod postgres stayed **healthy** (Created `2026-08-06`, Up 3 months). Seed gates: profile created=0 updated=35; shelf shelvesCreated=0; UserReportTemplateSeedGate skipped. Host poll 1 and LAN `http://10.100.128.26:8080/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`). `FORCE_XAF_DB_UPDATE` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on Created `2026-10-08T05:34:08Z` until the next staging recreate.
- **Skill**: setup-docker-engine
### 2026-11-13 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1031`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:181cafc4f25f` Created `2026-11-13T09:03:21Z` (replaces `169e834a47ed` `2026-11-12T12:23Z`). Module assembly `1.0.0.1031` (ignore DLL noise `1.0.0.2013`). Prod postgres stayed **healthy** (Created `2026-08-06`, Up 3 months). Seed gates: profile created=0 updated=35; shelf shelvesCreated=0; UserReportTemplateSeedGate skipped. Host poll 1 and LAN `http://10.100.128.26:8080/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`). `FORCE_XAF_DB_UPDATE` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on Created `2026-10-08T05:34:08Z` until the next staging recreate.
- **Skill**: setup-docker-engine
### 2026-11-13 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1034`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:199c8b755a9f` Created `2026-11-13T10:54:48Z` (replaces `181cafc4f25f` `2026-11-13T09:03Z`). Module assembly `1.0.0.1034` (ignore DLL noise `1.0.0.2013`). Prod postgres stayed **healthy** (Created `2026-08-06`, Up 3 months). Seed gates: profile created=0 updated=35; shelf shelvesCreated=0; UserReportTemplateSeedGate skipped. Host poll 1 and LAN `http://10.100.128.26:8080/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`). `FORCE_XAF_DB_UPDATE` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on Created `2026-10-08T05:34:08Z` until the next staging recreate.
- **Skill**: setup-docker-engine
### 2026-11-16 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1042`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:02946e17afdd` Created `2026-11-16T11:52:02Z` (replaces `199c8b755a9f` `2026-11-13T10:54Z`). Module assembly `1.0.0.1042` (ignore DLL noise `1.0.0.2013`). Prod postgres stayed **healthy** (Created `2026-08-06`, Up 3 months). Seed gates: profile created=0 updated=35; shelf shelvesCreated=0; UserReportTemplateSeedGate skipped. Host poll 1 and LAN `http://10.100.128.26:8080/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`). `FORCE_XAF_DB_UPDATE` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on Created `2026-10-08T05:34:08Z` until the next staging recreate.
- **Skill**: setup-docker-engine
### 2026-11-17 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1044`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:5c5975597ee6` Created `2026-11-17T06:05:29Z` (replaces `02946e17afdd` `2026-11-16T11:52Z`). Module assembly `1.0.0.1044` (ignore DLL noise `1.0.0.2013`). Prod postgres stayed **healthy** (Created `2026-08-06`, Up 3 months). Seed gates: profile created=0 updated=35; shelf shelvesCreated=0; UserReportTemplateSeedGate skipped. Host poll 1 and LAN `http://10.100.128.26:8080/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`). `FORCE_XAF_DB_UPDATE` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on Created `2026-10-08T05:34:08Z` until the next staging recreate.
- **Skill**: setup-docker-engine
### 2026-11-17 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1052`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:375ce7014bdf` Created `2026-11-17T08:22:00Z` (replaces `5c5975597ee6` `2026-11-17T06:05Z`). Module assembly `1.0.0.1052` (ignore DLL noise `1.0.0.2013`). Prod postgres stayed **healthy** (Created `2026-08-06`, Up 3 months). Seed gates: profile created=0 updated=35; shelf shelvesCreated=0; UserReportTemplateSeedGate skipped. Host poll 1 and LAN `http://10.100.128.26:8080/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`). `FORCE_XAF_DB_UPDATE` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on Created `2026-10-08T05:34:08Z` until the next staging recreate.
- **Skill**: setup-docker-engine
### 2026-11-17 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1059`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:554bbf525475` Created `2026-11-17T11:07:30Z` (replaces `375ce7014bdf` `2026-11-17T08:22Z`). Module assembly `1.0.0.1059` (ignore DLL noise `1.0.0.2013`). Prod postgres stayed **healthy** (Created `2026-08-06`, Up 3 months). Seed gates: profile created=0 updated=35; shelf shelvesCreated=0; UserReportTemplateSeedGate skipped. Host poll 1 and LAN `http://10.100.128.26:8080/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`). `FORCE_XAF_DB_UPDATE` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on Created `2026-10-08T05:34:08Z` until the next staging recreate.
- **Skill**: setup-docker-engine
### 2026-11-17 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1061`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:a1f7ad2acbf2` Created `2026-11-17T12:11:55Z` (replaces `554bbf525475` `2026-11-17T11:07Z`). Module assembly `1.0.0.1061` (ignore DLL noise `1.0.0.2013`). Prod postgres stayed **healthy** (Created `2026-08-06`, Up 3 months). Seed gates: profile created=0 updated=35; shelf shelvesCreated=0; UserReportTemplateSeedGate skipped. Host poll 1 and LAN `http://10.100.128.26:8080/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`). `FORCE_XAF_DB_UPDATE` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on Created `2026-10-08T05:34:08Z` until the next staging recreate.
- **Skill**: setup-docker-engine
### 2026-11-18 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1062`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:76cd60d3caf3` Created `2026-11-18T05:02:52Z` (replaces `a1f7ad2acbf2` `2026-11-17T12:11Z`). Module assembly `1.0.0.1062` (ignore DLL noise `1.0.0.2013`). Prod postgres stayed **healthy** (Created `2026-08-06`, Up 3 months). Seed gates: profile created=0 updated=35; shelf shelvesCreated=0; UserReportTemplateSeedGate skipped. Host poll 1 and LAN `http://10.100.128.26:8080/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`). `FORCE_XAF_DB_UPDATE` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on Created `2026-10-08T05:34:08Z` until the next staging recreate.
- **Skill**: setup-docker-engine
### 2026-11-18 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1063`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:b48bd0f9f4c2` Created `2026-11-18T07:01:27Z` (replaces `76cd60d3caf3` `2026-11-18T05:02Z`). Module assembly `1.0.0.1063` (ignore DLL noise `1.0.0.2013`). Prod postgres stayed **healthy** (Created `2026-08-06`, Up 3 months). Seed gates: profile created=0 updated=35; shelf shelvesCreated=0; UserReportTemplateSeedGate skipped. Host poll 1 and LAN `http://10.100.128.26:8080/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`). `FORCE_XAF_DB_UPDATE` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on Created `2026-10-08T05:34:08Z` until the next staging recreate.
- **Skill**: setup-docker-engine
### 2026-11-18 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1065`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:f7aae48bd9c7` Created `2026-11-18T07:58:24Z` (replaces `b48bd0f9f4c2` `2026-11-18T07:01Z`). Module assembly `1.0.0.1065` (ignore DLL noise `1.0.0.2013`). Prod postgres stayed **healthy** (Created `2026-08-06`, Up 3 months). Seed gates: profile created=0 updated=35; shelf shelvesCreated=0; UserReportTemplateSeedGate skipped. Host poll 1 and LAN `http://10.100.128.26:8080/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`). `FORCE_XAF_DB_UPDATE` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on Created `2026-10-08T05:34:08Z` until the next staging recreate.
- **Skill**: setup-docker-engine
### 2026-11-23 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1072`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:02da0463f25e` Created `2026-11-23T06:07:40Z` (replaces `f7aae48bd9c7` `2026-11-18T07:58Z`). Module assembly `1.0.0.1072` (ignore DLL noise `1.0.0.2013`). Prod postgres stayed **healthy** (Created `2026-08-06`, Up 3 months). Seed gates: profile created=0 updated=35; org created=0. Host poll 1 and LAN `http://10.100.128.26:8080/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`). `FORCE_XAF_DB_UPDATE` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on Created `2026-10-08T05:34:08Z` until the next staging recreate.
- **Skill**: setup-docker-engine
### 2026-11-25 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1077`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:fe31c6790194` Created `2026-11-25T11:08:31Z` (replaces `02da0463f25e` `2026-11-23T06:07Z`). Module assembly `1.0.0.1077` (ignore DLL noise `1.0.0.2013`). Prod postgres stayed **healthy** (Created `2026-08-06`, Up 3 months). Seed gates: profile created=0 updated=35; shelf shelvesCreated=0; approval-leg scanned=171 assigned=0; UserReportTemplateSeedGate skipped. Host poll 1 and LAN `http://10.100.128.26:8080/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`). `FORCE_XAF_DB_UPDATE` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on Created `2026-10-08T05:34:08Z` until the next staging recreate.
- **Skill**: setup-docker-engine
### 2026-11-26 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1083`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:8065827fd350` Created `2026-11-26T09:29:43Z` (replaces `fe31c6790194` `2026-11-25T11:08Z`). Module assembly `1.0.0.1083` (ignore DLL noise `1.0.0.2013`). Prod postgres stayed **healthy** (Created `2026-08-06`, Up 3 months). Seed gates: profile created=0 updated=35; shelf shelvesCreated=0; approval-leg scanned=172 assigned=0; UserReportTemplateSeedGate skipped. Host poll 1 and LAN `http://10.100.128.26:8080/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`). `FORCE_XAF_DB_UPDATE` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on Created `2026-10-08T05:34:08Z` until the next staging recreate.
- **Skill**: setup-docker-engine
### 2026-11-26 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1089`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:6ac4798b9b8a` Created `2026-11-26T11:35:14Z` (replaces `8065827fd350` `2026-11-26T09:29Z`). Module assembly `1.0.0.1089` (ignore DLL noise `1.0.0.2013`). Prod postgres stayed **healthy** (Created `2026-08-06`, Up 3 months). Seed gates: profile created=0 updated=35; shelf shelvesCreated=0; org created=0. Host poll 1 and LAN `http://10.100.128.26:8080/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`). `FORCE_XAF_DB_UPDATE` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on Created `2026-10-08T05:34:08Z` until the next staging recreate.
- **Skill**: setup-docker-engine
### 2026-11-27 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1099`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:0afbb8295877` Created `2026-11-27T12:25:55Z` (replaces `6ac4798b9b8a` `2026-11-26T11:35Z`). Module assembly `1.0.0.1099` (ignore DLL noise `1.0.0.2013`). Prod postgres stayed **healthy** (Created `2026-08-06`, Up 3 months). Seed gates: profile created=0 updated=35; shelf shelvesCreated=0; org created=0. Host poll 1 and LAN `http://10.100.128.26:8080/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`). `FORCE_XAF_DB_UPDATE` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on Created `2026-10-08T05:34:08Z` until the next staging recreate.
- **Skill**: setup-docker-engine
### 2026-11-27 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1100`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod (earlier pull same-day found no digest change after cancelled publish #505; retry after Hub advanced).
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:4106a877f912` Created `2026-11-27T12:40:13Z` (replaces `0afbb8295877` `2026-11-27T12:25Z`). Module assembly `1.0.0.1100` (ignore DLL noise `1.0.0.2013`). Prod postgres stayed **healthy** (Created `2026-08-06`, Up 3 months). Seed gates: profile created=0 updated=35; shelf shelvesCreated=0; org created=0. Host poll 1 and LAN `http://10.100.128.26:8080/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`). `FORCE_XAF_DB_UPDATE` empty.
- **Fix**: Recreate **prod app only** once Hub `:latest` digest changed.
- **Prevent**: When Hub publish is **Cancelled** (concurrency `cancel-in-progress`), do not expect a new digest until a later push lands. Pull first; skip recreate when digest equals running app.
- **Skill**: setup-docker-engine
### 2026-11-28 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1104`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:f9ca682ec4df` Created `2026-11-28T06:04:02Z` (replaces `4106a877f912` `2026-11-27T12:40Z`). Module assembly `1.0.0.1104` (ignore DLL noise `1.0.0.2013`). Prod postgres stayed **healthy** (Created `2026-08-06`, Up 3 months). Seed gates: profile created=0 updated=35; shelf shelvesCreated=0; approval-leg scanned=182 assigned=0; UserReportTemplateSeedGate skipped. Host poll 1 and LAN `http://10.100.128.26:8080/LoginPage` → **200**. No `ValueManagerContext` in logs. Scan override still on (`AzureOpenAI` / `true`). `FORCE_XAF_DB_UPDATE` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. The pull updates the shared `latest` tag; the running staging container stays on Created `2026-10-08T05:34:08Z` until the next staging recreate.
- **Skill**: setup-docker-engine
### 2026-11-30 — Prod app hung on `10.100.128.26` (`Stack overflow`); port 80 dead, staging :8080 OK

- **Symptom**: Officers report production unreachable. Browser blank on wrong IP `10.100.178.26` (typo); real host is `10.100.128.26`. Even on correct IP, `http://10.100.128.26/` timed out while `:8080` returned 200 (staging).
- **Try**: SSH `visa2026-onprem-26`. Prod app container still `Up` but logs ended with `Stack overflow.`. Host curl to `:80` hung (`000` / max-time); `:8080` was staging. TCP 80 open but HTTP incomplete.
- **Test**: After `up -d --force-recreate --no-deps app` (three `-f` files, no staging touch), host poll reached LoginPage **200** (~try 8); workstation `http://10.100.128.26/LoginPage` → **200**. Postgres untouched healthy.
- **Fix**: Recreate **prod app only** to clear the crashed/wedged process.
- **Prevent**: Blank page + wrong octet (`.178` vs `.128`) is a client URL typo — confirm IP. If `:80` hangs but `:8080` works, check prod logs for `Stack overflow` / process death before blaming network. Staging must stay on 8080; do not recreate it for a prod hang.
- **Skill**: setup-docker-engine
### 2026-11-30 — Root cause fix: location editor StackOverflow (`EnsureExists` mutate-on-read)

- **Symptom**: Prod app hung after `Stack overflow.` / `Aborted (core dumped)` while opening case location chips.
- **Try**: Stack showed `CommaSeparatedMultiSelectPropertyEditor.ReadValueCore` ↔ `EnsureHydrated` ↔ `CaseSavedLocation.EnsureExists` recursion. `EnsureExists` always mutated existing rows (`Text`/`Source`/`UsedAtUtc`) and returned true.
- **Fix**: `EnsureExists` no-ops when row already `User` (promote `Lookup→User` once only). Editor `ReadValueCore` guarded with `_inReadOrHydrate` so ObjectSpace changes during hydrate cannot re-enter. Isolated Blazor build succeeded.
- **Prevent**: Never mutate ObjectSpace from property-editor read/hydrate without a re-entrancy guard. Deploy via Hub publish then recreate prod app on `.26`.
- **Skill**: setup-docker-engine
### 2026-11-30 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1115`; location StackOverflow fix)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod (includes `EnsureExists` / editor re-entrancy fix).
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:b26598a9ead5` Created `2026-11-30T08:17:23Z` (replaces `f9ca682ec4df` `2026-11-28T06:04Z`). Module assembly `1.0.0.1115` (ignore DLL noise `1.0.0.2013`). Prod postgres stayed **healthy**. Seed gates: profile updated=35. Host poll ~8 and LAN `http://10.100.128.26/LoginPage` → **200**. No `Stack overflow` / `ValueManagerContext` in new logs. Scan override still on (`AzureOpenAI` / `true`). `FORCE_XAF_DB_UPDATE` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-02 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1127`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:2ba6703bf69e` Created `2026-12-02T05:23:34Z` (replaces `b26598a9ead5` `2026-11-30T08:17Z`). Module assembly `1.0.0.1127` (ignore DLL noise `1.0.0.2013`). Prod postgres stayed **healthy**. Seed gates: profile updated=35. Host poll ~9 and LAN `http://10.100.128.26/LoginPage` → **200**. No `Stack overflow` / `ValueManagerContext`. Scan override still on (`AzureOpenAI` / `true`). `FORCE_XAF_DB_UPDATE` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-02 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1130`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:2aef42ed9eaf` Created `2026-12-02T07:09:43Z` (replaces `2ba6703bf69e` `2026-12-02T05:23Z`). Module assembly `1.0.0.1130` (ignore DLL noise `1.0.0.2013`). Prod postgres stayed **healthy**. Seed gates: profile updated=35. Host poll ~9 and LAN `http://10.100.128.26/LoginPage` → **200**. No `Stack overflow` / `ValueManagerContext`. Scan override still on (`AzureOpenAI` / `true`). `FORCE_XAF_DB_UPDATE` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-02 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1132`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** run `remote-compose-sql-up.sh`. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:64dd544ec969` Created `2026-12-02T08:01:42Z` (replaces `2aef42ed9eaf` `2026-12-02T07:09Z`). Module assembly `1.0.0.1132` (ignore DLL noise `1.0.0.2013`). Prod postgres stayed **healthy**. Seed gates: profile updated=35. Host poll ~9 and LAN `http://10.100.128.26/LoginPage` → **200**. No `Stack overflow` / `ValueManagerContext`. Scan override still on (`AzureOpenAI` / `true`). `FORCE_XAF_DB_UPDATE` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-02 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1134` / `9f6c5235`)

- **Symptom**: Deploy commit `9f6c5235` (Edit template without config switch; assembly `1.0.0.1134`) from Hub to Ubuntu prod. Commit was already on `origin/master`.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:f25f3480352a` Created `2026-12-02T09:21:31Z` (replaces `64dd544ec969` `2026-12-02T08:01Z`). Module assembly `1.0.0.1134` (ignore `1.0.0.2013`). Prod postgres **healthy**. Seed gates: profile updated=35. Host poll ~6 and LAN `http://10.100.128.26/LoginPage` → **200**. No `Stack overflow`. Scan override on; `FORCE_XAF` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: Confirm `origin/master` contains the target commit before pull; Hub `:latest` must match the desired assembly (here `1134`).
- **Skill**: setup-docker-engine
### 2026-12-02 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1136`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:df118e337c25` Created `2026-12-02T10:42:11Z` (replaces `f25f3480352a` `2026-12-02T09:21Z`). Module assembly `1.0.0.1136` (ignore `1.0.0.2013`). Prod postgres **healthy**. Seed gates: profile updated=35. Host poll ~8 and LAN `http://10.100.128.26/LoginPage` → **200**. No `Stack overflow`. Scan override on; `FORCE_XAF` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-02 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1138`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:7d390a6fd50f` Created `2026-12-02T11:15:32Z` (replaces `df118e337c25` `2026-12-02T10:42Z`). Module assembly `1.0.0.1138` (ignore `1.0.0.2013`). Prod postgres **healthy**. Seed gates: profile updated=35. Host poll ~9 and LAN `http://10.100.128.26/LoginPage` → **200**. No `Stack overflow`. Scan override on; `FORCE_XAF` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-02 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1139`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:7e30017f8a93` Created `2026-12-02T11:38:01Z` (replaces `7d390a6fd50f` `2026-12-02T11:15Z`). Module assembly `1.0.0.1139` (ignore `1.0.0.2013`). Prod postgres **healthy**. Seed gates: profile updated=35. Host poll ~9 and LAN `http://10.100.128.26/LoginPage` → **200**. No `Stack overflow`. Scan override on; `FORCE_XAF` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-02 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1141`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:7ae11f27f0b5` (replaces `7e30017f8a93` Created `2026-12-02T11:40Z`). Module assembly `1.0.0.1141` (ignore `1.0.0.2013`). Prod postgres **healthy**. Host poll 3 and LAN `http://10.100.128.26/LoginPage` → **200**. No `Stack overflow`. Scan override on; `FORCE_XAF` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-02 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1143`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:97ef83647258` Created `2026-12-02T12:02:55Z` (replaces `7ae11f27f0b5`). Module assembly `1.0.0.1143` (ignore `1.0.0.2013`). Prod postgres **healthy**. Host poll 3 and LAN `http://10.100.128.26/LoginPage` → **200**. No `Stack overflow`. Scan override on; `FORCE_XAF` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. Pipe remote bash with LF (not CRLF) so `docker compose ps` does not see `ps\r`.
- **Skill**: setup-docker-engine
### 2026-12-03 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1146`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:0fdf95958b61` Created `2026-12-03T08:34:13Z` (replaces `97ef83647258`). Module assembly `1.0.0.1146` (ignore `1.0.0.2013`). Prod postgres **healthy**. Host poll 1 and LAN `http://10.100.128.26/LoginPage` → **200**. No `Stack overflow`. Scan override on; `FORCE_XAF` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. Prefer writing remote bash via `[IO.File]::WriteAllText` LF + `cmd /c type | ssh bash -s` (avoid `tr -d "\r"` which deletes the letter `r`).
- **Skill**: setup-docker-engine
### 2026-12-03 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1148`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:319a2d6edf8f` Created `2026-12-03T10:45:23Z` (replaces `0fdf95958b61`). Module assembly `1.0.0.1148` (ignore `1.0.0.2013`). Prod postgres **healthy**. Host poll 3 and LAN `http://10.100.128.26/LoginPage` → **200**. No `Stack overflow`. Scan override on; `FORCE_XAF` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-04 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1151`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:2b3dd5e8d0ac` Created `2026-12-04T08:58:45Z` (replaces `319a2d6edf8f`). Module assembly `1.0.0.1151` (ignore `1.0.0.2013`). Prod postgres **healthy**. Host poll 3 and LAN `http://10.100.128.26/LoginPage` → **200**. No `Stack overflow`. Scan override on; `FORCE_XAF` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-05 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1153`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:fc403bcbffe3` Created `2026-12-04T12:50:15Z` (replaces `2b3dd5e8d0ac`). Module assembly `1.0.0.1153` (ignore `1.0.0.2013`). Prod postgres **healthy**. Host poll 4 and LAN `http://10.100.128.26/LoginPage` → **200**. No `Stack overflow`. Scan override on; `FORCE_XAF` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-05 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1157`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:3cb12f8fcb47` Created `2026-12-05T05:00:07Z` (replaces `fc403bcbffe3`). Module assembly `1.0.0.1157` (ignore `1.0.0.2013`). Prod postgres **healthy**. Host poll 4 and LAN `http://10.100.128.26/LoginPage` → **200**. No `Stack overflow`. Scan override on; `FORCE_XAF` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-05 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1161`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:d8c8c83de198` Created `2026-12-05T05:29:34Z` (replaces `3cb12f8fcb47`). Module assembly `1.0.0.1161` (ignore `1.0.0.2013`). Prod postgres **healthy**. Host poll 3 and LAN `http://10.100.128.26/LoginPage` → **200**. No `Stack overflow`. Scan override on; `FORCE_XAF` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-05 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1163`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:b403a258c38c` Created `2026-12-05T06:12:16Z` (replaces `d8c8c83de198`). Module assembly `1.0.0.1163` (ignore `1.0.0.2013`). Prod postgres **healthy**. Host poll 3 and LAN `http://10.100.128.26/LoginPage` → **200**. No `Stack overflow`. Scan override on; `FORCE_XAF` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-05 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1166`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:5f23f62fec20` Created `2026-12-05T07:19:54Z` (replaces `b403a258c38c`). Module assembly `1.0.0.1166` (ignore `1.0.0.2013`). Prod postgres **healthy**. Host poll 3 and LAN `http://10.100.128.26/LoginPage` → **200**. No `Stack overflow`. Scan override on; `FORCE_XAF` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-07 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1171`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:ddd6fe894c79` Created `2026-12-07T12:29:40Z` (replaces `5f23f62fec20`). Module assembly `1.0.0.1171` (ignore `1.0.0.2013`). Prod postgres **healthy**. Host poll 3 and LAN `http://10.100.128.26/LoginPage` → **200**. No `Stack overflow`. Scan override on; `FORCE_XAF` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-08 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1173`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:33aca5d42c7b` Created `2026-12-08T06:06:48Z` (replaces `ddd6fe894c79`). Module assembly `1.0.0.1173` (ignore `1.0.0.2013`). Prod postgres **healthy**. Host poll 3 and LAN `http://10.100.128.26/LoginPage` → **200**. No `Stack overflow`. Scan override on; `FORCE_XAF` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-08 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1175`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:c7fc2261b109` Created `2026-12-08T07:43:02Z` (replaces `33aca5d42c7b`). Module assembly `1.0.0.1175` (ignore `1.0.0.2013`). Prod postgres **healthy**. Host poll 3 and LAN `http://10.100.128.26/LoginPage` → **200**. No `Stack overflow`. Scan override on; `FORCE_XAF` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine

### 2026-12-08 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1176`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod after publish run 48016642999 (commit 50a50946).
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:f6007d39ce16` Created `2026-12-08T08:10:02Z` (replaces `c7fc2261b109`). Module assembly `1.0.0.1176` (ignore `1.0.0.2013`). Prod postgres **healthy**. Host poll 2 and LAN `http://10.100.128.26/LoginPage` → **200**. No `Stack overflow`.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-08 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1178`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:451fcc111657` Created `2026-12-08T10:30:50Z` (replaces `f6007d39ce16`). Module assembly `1.0.0.1178` (ignore `1.0.0.2013`). Prod postgres **healthy**. Host poll 3 and LAN `http://10.100.128.26/LoginPage` → **200**. No `Stack overflow`. Scan override on; `FORCE_XAF` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-08 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1179`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:949e9316ea8c` Created `2026-12-08T12:26:43Z` (replaces `451fcc111657`). Module assembly `1.0.0.1179` (ignore `1.0.0.2013`). Prod postgres **healthy**. Host poll 2 and LAN `http://10.100.128.26/LoginPage` → **200**. No `Stack overflow`. Scan override on; `FORCE_XAF` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-09 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1184`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:abf463847441` Created `2026-12-09T10:18:26Z` (replaces `949e9316ea8c`). Module assembly `1.0.0.1184` (ignore `1.0.0.2013`). Prod postgres **healthy**. Host poll 3 and LAN `http://10.100.128.26/LoginPage` → **200**. No `Stack overflow`. Scan override on; `FORCE_XAF` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-10 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1185`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:f27e178037f1` Created `2026-12-10T04:41:41Z` (replaces `abf463847441`). Module assembly `1.0.0.1185` (ignore `1.0.0.2013`). Prod postgres **healthy**. Host poll 2 and LAN `http://10.100.128.26/LoginPage` → **200**. No `Stack overflow`. Scan override on; `FORCE_XAF` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-10 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1187`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:50222f6337e5` Created `2026-12-10T05:02:01Z` (replaces `f27e178037f1`). Module assembly `1.0.0.1187` (ignore `1.0.0.2013`). Prod postgres **healthy**. Host poll 4 and LAN `http://10.100.128.26/LoginPage` → **200**. No `Stack overflow`. Scan override on; `FORCE_XAF` empty.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-10 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1189`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:a6dec5ce9a9c` Created `2026-12-10T06:19:26Z` (replaces `50222f6337e5`). Module assembly `1.0.0.1189` (ignore `1.0.0.2013`). Prod postgres **healthy**. Host poll 6 and LAN `http://10.100.128.26/LoginPage` → **200**. No `Stack overflow`. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-10 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1190`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:7df57c23917a` Created `2026-12-10T06:58:11Z` (replaces `a6dec5ce9a9c`). Module assembly `1.0.0.1190` (ignore `1.0.0.2013`). Prod postgres **healthy**. Host poll 3 and LAN `http://10.100.128.26/LoginPage` → **200**. No `Stack overflow`. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-10 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1192`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:14e80b356c1d` Created `2026-12-10T07:29:11Z` (replaces `7df57c23917a`). Module assembly `1.0.0.1192` (ignore `1.0.0.2013`). Prod postgres **healthy**. Host poll 5 and LAN `http://10.100.128.26/LoginPage` → **200**. No `Stack overflow`. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-11 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1197`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:58fd98803b88` Created `2026-12-11T07:31:22Z` (replaces `14e80b356c1d`). Module assembly `1.0.0.1197` (ignore `1.0.0.2013`). Prod postgres **healthy**. Host poll 6 and LAN `http://10.100.128.26/LoginPage` → **200**. No `Stack overflow`. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-14 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1205`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:bdfcc686fcf0` Created `2026-12-14T06:41:52Z` (replaces `58fd98803b88`). Module assembly `1.0.0.1205` (ignore `1.0.0.2013`). Prod postgres **healthy**. Host poll 4 and LAN `http://10.100.128.26/LoginPage` → **200**. No `Stack overflow`. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-14 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1208`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:03e58f28766c` Created `2026-12-14T07:33:41Z` (replaces `bdfcc686fcf0`). Module assembly `1.0.0.1208` (ignore `1.0.0.2013`). Prod postgres **healthy**. Host poll 3 and LAN `http://10.100.128.26/LoginPage` → **200**. No `Stack overflow`. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-14 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1210`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:b1733e4c9c34` Created `2026-12-14T09:54:36Z` (replaces `03e58f28766c`). Module assembly `1.0.0.1210` (ignore `1.0.0.2013`). Prod postgres **healthy**. Host poll 4 and LAN `http://10.100.128.26/LoginPage` → **200**. No `Stack overflow`. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-14 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1212`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:6e91e3ebe785` Created `2026-12-14T10:54:32Z` (replaces `b1733e4c9c34`). Module assembly `1.0.0.1212` (ignore `1.0.0.2013`). Prod postgres **healthy**. Host poll 5 and LAN `http://10.100.128.26/LoginPage` → **200**. No `Stack overflow`. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-14 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1214`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:4a6d451d8ade` Created `2026-12-14T12:37:36Z` (replaces `6e91e3ebe785`). Module assembly `1.0.0.1214` (ignore `1.0.0.2013`). Prod postgres **healthy**. Host poll 4 and LAN `http://10.100.128.26/LoginPage` → **200**. No `Stack overflow`. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-15 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1222`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:6bd230e3862d` Created `2026-12-15T06:47:13Z` (replaces `4a6d451d8ade`). Module assembly `1.0.0.1222` (ignore `1.0.0.2013`). Prod postgres **healthy**. Host poll 5 and LAN `http://10.100.128.26/LoginPage` → **200**. No `Stack overflow`. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-15 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1229`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:6bcaa15d93c7` Created `2026-12-15T07:58:02Z` (replaces `6bd230e3862d`). Module assembly `1.0.0.1229` (ignore `1.0.0.2013` / `1.0.0.20130`). Prod postgres **healthy**. Host `http://127.0.0.1/LoginPage` → **200**. No `Stack overflow`. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1. (Container has no `curl`; poll from host.)
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. Prefer host/`wget` health checks — app image may lack `curl`.
- **Skill**: setup-docker-engine
### 2026-12-15 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1232`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:0c46d0475758` Created `2026-12-15T09:02:48Z` (replaces `6bcaa15d93c7`). Module assembly `1.0.0.1232` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 4 `http://127.0.0.1/LoginPage` → **200**. No `Stack overflow`. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. Health-check from the host (app image may lack `curl`).
- **Skill**: setup-docker-engine
### 2026-12-15 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1234`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:ed7b423723bb` Created `2026-12-15T09:52:14Z` (replaces `0c46d0475758`). Module assembly `1.0.0.1234` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 6 `http://127.0.0.1/LoginPage` → **200**. No `Stack overflow`. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. Health-check from the host (app image may lack `curl`).
- **Skill**: setup-docker-engine
### 2026-12-15 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1235`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:fb64ef3db137` Created `2026-12-15T10:16:13Z` (replaces `ed7b423723bb`). Module assembly `1.0.0.1235` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 5 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. Health-check from the host (app image may lack `curl`).
- **Skill**: setup-docker-engine
### 2026-12-15 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1236`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:2ff68aa6c7e5` Created `2026-12-15T11:54:58Z` (replaces `fb64ef3db137`). Module assembly `1.0.0.1236` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 5 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. Health-check from the host (app image may lack `curl`).
- **Skill**: setup-docker-engine
### 2026-12-15 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1238`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:57ebaed5a569` Created `2026-12-15T12:16:22Z` (replaces `2ff68aa6c7e5`). Module assembly `1.0.0.1238` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 5 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. Health-check from the host (app image may lack `curl`).
- **Skill**: setup-docker-engine
### 2026-12-16 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1240`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:03df0b4a03a0` Created `2026-12-16T05:50:10Z` (replaces `57ebaed5a569`). Module assembly `1.0.0.1240` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 6 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. Health-check from the host (app image may lack `curl`).
- **Skill**: setup-docker-engine
### 2026-12-16 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1242`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:8b1b6c25a10e` Created `2026-12-16T07:51:05Z` (replaces `03df0b4a03a0`). Module assembly `1.0.0.1242` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 5 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. Health-check from the host (app image may lack `curl`).
- **Skill**: setup-docker-engine
### 2026-12-16 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1243`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:c4ab93f18bd3` Created `2026-12-16T08:08:39Z` (replaces `8b1b6c25a10e`). Module assembly `1.0.0.1243` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 5 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. Health-check from the host (app image may lack `curl`).
- **Skill**: setup-docker-engine
### 2026-12-16 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1244`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:02b2fd6698c3` Created `2026-12-16T08:31:38Z` (replaces `c4ab93f18bd3`). Module assembly `1.0.0.1244` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 6 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. Health-check from the host (app image may lack `curl`).
- **Skill**: setup-docker-engine
### 2026-12-16 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1245`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:40c16ca26971` Created `2026-12-16T08:53:00Z` (replaces `02b2fd6698c3`). Module assembly `1.0.0.1245` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 5 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. Health-check from the host (app image may lack `curl`).
- **Skill**: setup-docker-engine
### 2026-12-16 — Hub latest recreate on `10.100.128.26` prod only (no newer image; still `1.0.0.1245`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Pull reported already current (`sha256:40c16ca26971`). Did **not** recreate staging. Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Same image Created `2026-12-16T08:53:00Z`. Module assembly `1.0.0.1245`. Host poll 5 LoginPage → **200**. Scan override on; `FORCE_XAF` empty. LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only** (no digest change).
- **Prevent**: If Hub has no newer digest, say so clearly after verify — do not claim a new Module build.
- **Skill**: setup-docker-engine
### 2026-12-16 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1246`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:4faa27260231` Created `2026-12-16T11:57:02Z` (replaces `40c16ca26971`). Module assembly `1.0.0.1246` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 5 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. Health-check from the host (app image may lack `curl`).
- **Skill**: setup-docker-engine
### 2026-12-17 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1249`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:74aaa2899396` Created `2026-12-17T07:04:04Z` (replaces `4faa27260231`). Module assembly `1.0.0.1249` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 6 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. Health-check from the host (app image may lack `curl`).
- **Skill**: setup-docker-engine
### 2026-12-17 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1251`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:4293521cfb44` Created `2026-12-17T09:04:25Z` (replaces `74aaa2899396`). Module assembly `1.0.0.1251` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 4 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. Health-check from the host (app image may lack `curl`).
- **Skill**: setup-docker-engine
### 2026-12-17 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1253`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:94991bfbde0b` Created `2026-12-17T10:34:16Z` (replaces `4293521cfb44`). Module assembly `1.0.0.1253` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 5 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. Health-check from the host (app image may lack `curl`).
- **Skill**: setup-docker-engine
### 2026-12-17 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1254`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:2ed60c0fa75c` Created `2026-12-17T10:43:35Z` (replaces `94991bfbde0b`). Module assembly `1.0.0.1254` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 5 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. Health-check from the host (app image may lack `curl`).
- **Skill**: setup-docker-engine
### 2026-12-17 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1255`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:696f7e5f14ce` Created `2026-12-17T11:07:00Z` (replaces `2ed60c0fa75c`). Module assembly `1.0.0.1255` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 5 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. Health-check from the host (app image may lack `curl`).
- **Skill**: setup-docker-engine
### 2026-12-17 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1256`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:5acb1f349008` Created `2026-12-17T11:30:58Z` (replaces `696f7e5f14ce`). Module assembly `1.0.0.1256` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 5 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. Health-check from the host (app image may lack `curl`).
- **Skill**: setup-docker-engine
### 2026-12-17 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1257`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:70a04fd06d32` Created `2026-12-17T12:21:05Z` (replaces `5acb1f349008`). Module assembly `1.0.0.1257` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 4 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. Health-check from the host (app image may lack `curl`).
- **Skill**: setup-docker-engine
### 2026-12-18 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1260`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:c2f6c0751f09` Created `2026-12-18T07:24:14Z` (replaces `70a04fd06d32`). Module assembly `1.0.0.1260` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 5 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. Health-check from the host (app image may lack `curl`).
- **Skill**: setup-docker-engine
### 2026-12-18 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1263`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:9e52350b850f` Created `2026-12-18T10:59:02Z` (replaces `c2f6c0751f09`). Module assembly `1.0.0.1263` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 5 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. Health-check from the host (app image may lack `curl`).
- **Skill**: setup-docker-engine
### 2026-12-19 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1263`, no newer Hub digest)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Hub `latest` was already local (`sha256:9e52350b850f`, Created `2026-12-18T10:59:02Z`); pull downloaded no new layers. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image still `sha256:9e52350b850f`. Module assembly `1.0.0.1263` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 5 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1. Recreated prod app Created `2026-12-19T06:58:23Z`.
- **Fix**: Recreate **prod app only** on the same Hub digest; report that Hub had no newer image.
- **Prevent**: Compare RepoDigest after pull. When Hub is already current, still recreate if the request is a deploy, and state that no newer image was published. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-21 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1273`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:ee5a01824be2` Created `2026-12-21T09:25:09Z` (replaces `c44706b51c89`). Module assembly `1.0.0.1273` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 5 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. Health-check from the host (app image may lack `curl`).
- **Skill**: setup-docker-engine
### 2026-12-21 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1275`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:c8d84c3bf53e` Created `2026-12-21T10:33:09Z` (replaces `ee5a01824be2`). Module assembly `1.0.0.1275` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 5 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. Health-check from the host (app image may lack `curl`).
- **Skill**: setup-docker-engine
### 2026-12-22 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1280`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:baeb06a9f20c` Created `2026-12-22T08:28:16Z` (replaces `c8d84c3bf53e`). Module assembly `1.0.0.1280` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 6 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. Health-check from the host (app image may lack `curl`).
- **Skill**: setup-docker-engine
### 2026-12-22 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1283`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:18f4f37578df` Created `2026-12-22T10:55:53Z` (replaces `baeb06a9f20c`). Module assembly `1.0.0.1283` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 6 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. Health-check from the host (app image may lack `curl`).
- **Skill**: setup-docker-engine
### 2026-12-22 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1285`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:efa0ae961684` Created `2026-12-22T12:23:24Z` (replaces `18f4f37578df`). Module assembly `1.0.0.1285` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 6 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. Health-check from the host (app image may lack `curl`).
- **Skill**: setup-docker-engine
### 2026-12-23 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1286`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:32e62ad4cd7d` Created `2026-12-23T05:16:39Z` (replaces `efa0ae961684`). Module assembly `1.0.0.1286` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 5 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. Health-check from the host (app image may lack `curl`).
- **Skill**: setup-docker-engine
### 2026-12-23 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1287`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:5d5f7dc14a61` Created `2026-12-23T05:36:59Z` (replaces `32e62ad4cd7d`). Module assembly `1.0.0.1287` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 5 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. Health-check from the host (app image may lack `curl`).
- **Skill**: setup-docker-engine
### 2026-12-23 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1288`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:fcf8997e2c22` Created `2026-12-23T06:04:12Z` (replaces `5d5f7dc14a61`). Module assembly `1.0.0.1288` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 5 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. Health-check from the host (app image may lack `curl`).
- **Skill**: setup-docker-engine
### 2026-12-23 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1289`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. From `/opt/visa2026-prod`: three `-f` files including scan override, `pull app` then `up -d --force-recreate --no-deps app`. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:173cdd964f3c` Created `2026-12-23T06:30:28Z` (replaces `fcf8997e2c22`). Module assembly `1.0.0.1289` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 5 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: When the request names prod, do not recreate the staging app. Keep the scan override in the prod `-f` chain. Health-check from the host (app image may lack `curl`).
- **Skill**: setup-docker-engine
### 2026-12-23 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1291`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. One script: `pull app`, `up -d --force-recreate --no-deps app`, poll, verify, using the three `-f` files. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:6f28c171fde2` Created `2026-12-23T07:42:46Z` (replaces `173cdd964f3c`). Module assembly `1.0.0.1291` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 7 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: Pull, recreate and verify in one SSH script to save a round trip. Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-23 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1293`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. One script: `pull app`, `up -d --force-recreate --no-deps app`, poll, verify, using the three `-f` files. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:120a1a41ec54` Created `2026-12-23T08:00:00Z` (replaces `6f28c171fde2`). Module assembly `1.0.0.1293` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 7 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-24 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1295`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. One script: `pull app`, `up -d --force-recreate --no-deps app`, poll, verify, using the three `-f` files. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:a7604266d0a4` Created `2026-12-24T09:21:06Z` (replaces `120a1a41ec54`). Module assembly `1.0.0.1295` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 7 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-24 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1295`, no newer Hub digest)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. One script: `pull app`, `up -d --force-recreate --no-deps app`, poll, verify, using the three `-f` files. Hub `latest` was already local (`sha256:a7604266d0a4`, Created `2026-12-24T09:21:06Z`); pull downloaded no new image. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image still `sha256:a7604266d0a4`. Module assembly `1.0.0.1295` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 7 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1. Recreated prod app Created `2026-12-24T10:23:37Z`.
- **Fix**: Recreate **prod app only** on the same Hub digest; report that Hub had no newer image.
- **Prevent**: Compare RepoDigest after pull. When Hub is already current, still recreate if the request is a deploy, and state that no newer image was published.
- **Skill**: setup-docker-engine
### 2026-12-24 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1297`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod. Earlier the same day Hub `latest` was still `1.0.0.1295` while `origin/master` was already `1.0.0.1297` (`508eb447`) and Docker Hub publish was still in progress.
- **Try**: After publish completed success, SSH `visa2026-onprem-26`. One script: `pull app`, `up -d --force-recreate --no-deps app`, poll, verify, using the three `-f` files. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`.
- **Test**: Image `sha256:2396a6dce09d` Created `2026-12-24T10:41:12Z` (replaces `a7604266d0a4`). Module assembly `1.0.0.1297` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 7 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: If Hub digest did not move, check whether master was pushed and whether `Build and Publish to Docker Hub` is still running before saying there is no new version.
- **Skill**: setup-docker-engine
### 2026-12-24 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1300`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. One script: `pull app`, `up -d --force-recreate --no-deps app`, poll, verify, using the three `-f` files. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`. Hub publish for `5116be59` had completed success; an earlier `ea73cb3f` publish was cancelled.
- **Test**: Image `sha256:eec6afe74fee` Created `2026-12-24T11:56:59Z` (replaces `2396a6dce09d`). Module assembly `1.0.0.1300` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 7 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: Keep the scan override in the prod `-f` chain. If a newer master commit cancelled an in-progress Hub publish, wait for the latest successful publish before recreating.
- **Skill**: setup-docker-engine
### 2026-12-25 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1303`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. One script: `pull app`, `up -d --force-recreate --no-deps app`, poll, verify, using the three `-f` files. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`. Hub publish for `33e3a11d` had completed success.
- **Test**: Image `sha256:119db968044d` Created `2026-12-25T07:52:39Z` (replaces `eec6afe74fee`). Module assembly `1.0.0.1303` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 7 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-25 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1304`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. One script: `pull app`, `up -d --force-recreate --no-deps app`, poll, verify, using the three `-f` files. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`. Hub publish for `0b48b97f` had completed success.
- **Test**: Image `sha256:ff06c7c47a10` Created `2026-12-25T08:14:39Z` (replaces `119db968044d`). Module assembly `1.0.0.1304` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 7 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine
### 2026-12-25 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1306`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. One script: `pull app`, `up -d --force-recreate --no-deps app`, poll, verify, using the three `-f` files. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`. Hub `latest` had already moved to the `1.0.0.1306` image even while the Actions publish run for `d3e72042` still showed in progress.
- **Test**: Image `sha256:1d25dc5ae0ee` Created `2026-12-25T11:40:09Z` (replaces `ff06c7c47a10`). Module assembly `1.0.0.1306` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 7 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: Trust the Hub digest and Module version after pull. An Actions run can still show in progress after `latest` has already been pushed.
- **Skill**: setup-docker-engine

### 2026-12-26 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1308`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. One script: `pull app`, `up -d --force-recreate --no-deps app`, poll, verify, using the three `-f` files. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`. Hub publish for `799b6425` had completed success.
- **Test**: Image `sha256:9a5c45c47e6c` Created `2026-12-26T07:32:32Z` (replaces `1d25dc5ae0ee`). Module assembly `1.0.0.1308` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 7 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine

### 2026-12-26 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1310`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. One script: `pull app`, `up -d --force-recreate --no-deps app`, poll, verify, using the three `-f` files. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`. Hub publish for `b5775a2b` had completed success.
- **Test**: Image `sha256:358aeab60555` Created `2026-12-26T11:19:56Z` (replaces `9a5c45c47e6c`). Module assembly `1.0.0.1310` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 8 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine

### 2026-12-26 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1311`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. One script: `pull app`, `up -d --force-recreate --no-deps app`, poll, verify, using the three `-f` files. Did **not** recreate staging. Did **not** set `FORCE_XAF_DB_UPDATE`. Hub publish for `67b4e98a` had completed success.
- **Test**: Image `sha256:49cb2bc34fb0` Created `2026-12-26T11:36:21Z` (replaces `358aeab60555`). Module assembly `1.0.0.1311` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 7 `http://127.0.0.1/LoginPage` → **200**; LAN **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: Keep the scan override in the prod `-f` chain.
- **Skill**: setup-docker-engine

### 2026-12-28 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1313`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. One script: `pull app`, `up -d --force-recreate --no-deps app`, poll, verify, using the three `-f` files. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`. Hub publish for `4fc1a613` had completed success. Prod was already on `sha256:49cb2bc34fb0` (Created `2026-12-26T11:39:04Z`) before this pull, later than the previous recorded `1.0.0.1310` recreate.
- **Test**: Image `sha256:69d33c734a42` Created `2026-12-28T04:58:11Z` (replaces `49cb2bc34fb0`). Module assembly `1.0.0.1313` (ignore `1.0.0.20130`). Prod postgres **healthy**. Host poll 7 `http://127.0.0.1/LoginPage` → **200**. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: Record the digest that was actually running before recreate; another session may have deployed in between.
- **Skill**: setup-docker-engine

### 2026-12-29 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1319`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. One script: `pull app`, `up -d --force-recreate --no-deps app`, poll, verify, using the three `-f` files. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`. Hub publish and unit tests for `63997152` had completed success. Production had stayed on `1.0.0.1317`; `1.0.0.1318` was published and not deployed.
- **Test**: LoginPage 200 from the server and the LAN. Digest `sha256:3e231e626839` equals tag `1.0.0.1319`; it replaced `sha256:3d8b85d4ee78` (`1.0.0.1317`). Postgres container unchanged. No errors in the startup log. Disk 52% (135 GB free) after the previous image cleanup.
- **Skill**: setup-docker-engine

### 2026-12-28 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1317`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. One script: `pull app`, `up -d --force-recreate --no-deps app`, poll, verify, using the three `-f` files. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`. Hub publish and unit tests for `e18cf0c1` had completed success.
- **Test**: LoginPage 200 from the server and the LAN. Digest `sha256:3d8b85d4ee78` equals tag `1.0.0.1317`; it replaced `sha256:20d785816c05` (`1.0.0.1314`). Postgres container unchanged. No errors in the startup log.
- **Prevent**: End a script piped from PowerShell to `ssh ... bash -s` with a comment line. PowerShell adds a carriage return to the last line; on a `psql -d` line it became part of the database name and looked like a missing database. Disk is at 94% (18 GB free).
- **Skill**: setup-docker-engine

### 2026-12-28 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1314`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. One script: `pull app`, `up -d --force-recreate --no-deps app`, poll, verify, using the three `-f` files. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`. Hub publish and unit tests for `920cd07c` had completed success.
- **Test**: Image `sha256:20d785816c05` Created `2026-12-28T07:22:43Z` (replaces `69d33c734a42`). Module assembly `1.0.0.1314`. Prod postgres **healthy**. Host poll 7 `http://127.0.0.1/LoginPage` → **200**; LAN **200**. No errors in the startup log, 0 restarts. Scan override on; `FORCE_XAF` empty. `soffice --version` → LibreOffice 26.8.3.1.
- **Fix**: Recreate **prod app only**.
- **Prevent**: The template opener changed in this version. Each PC needs **Install on this PC** again.
- **Skill**: setup-docker-engine

### 2026-12-29 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1322`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. One script: `pull app`, `up -d --force-recreate --no-deps app`, poll, verify, using the three `-f` files. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`. Hub publish and unit tests for `76b2374f` had completed success. Production had stayed on `1.0.0.1319`; `1.0.0.1321` was published and not deployed.
- **Test**: LoginPage 200 from the server and the LAN. Digest `sha256:317add9ee0aa` equals tag `1.0.0.1322`; it replaced `sha256:3e231e626839` (`1.0.0.1319`). Module assembly `1.0.0.1322` (ignore `1.0.0.20130303`). Postgres container unchanged and **healthy**. Staging app unchanged. No errors in the startup log, 0 restarts. Scan override on (`AzureOpenAI` / `true`); `FORCE_XAF` unset. `soffice --version` → LibreOffice 26.8.3.1. Disk 53% (134 GB free).
- **Fix**: Recreate **prod app only**.
- **Prevent**: Keep the scan override in the prod `-f` chain. Confirm Module version from the running DLL; `python3` and `strings` are not in the app container, so copy the DLL to the host first.
- **Skill**: setup-docker-engine

### 2026-12-29 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1323`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. Pull `app`, then `up -d --force-recreate --no-deps app`, using the three `-f` files. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`. Hub `latest` and tag `1.0.0.1323` matched commit `e8ce50b2`. Production had been on `1.0.0.1322`.
- **Test**: LoginPage 200 from the server and the LAN. Digest `sha256:494c1f84e367` equals tag `1.0.0.1323`; it replaced `sha256:317add9ee0aa` (`1.0.0.1322`). Module assembly `1.0.0.1323`. Postgres container unchanged and **healthy**. Staging app unchanged. No `fail:` / `Invalid column` in the startup log, 0 restarts. Scan override on (`AzureOpenAI` / `true`); `FORCE_XAF` unset. `soffice --version` → LibreOffice 26.8.3.1. Disk 53% (133 GB free).
- **Fix**: Recreate **prod app only**.
- **Prevent**: Keep the scan override in the prod `-f` chain. On this Windows workstation, PowerShell strips nested quotes from `docker inspect --format`; inspect without a Go template, or pipe a bash script to `ssh ... bash -s` and end it with a comment line.
- **Skill**: setup-docker-engine

### 2026-12-29 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1324`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. Pull `app`, then `up -d --force-recreate --no-deps app`, using the three `-f` files. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`. Hub `latest` and tag `1.0.0.1324` matched commit `7d371fad`. Production had been on `1.0.0.1323`.
- **Test**: LoginPage 200 from the server and the LAN. Digest `sha256:aa02758e4bc6` equals tag `1.0.0.1324`; it replaced `sha256:494c1f84e367` (`1.0.0.1323`). Module assembly `1.0.0.1324`. Postgres container unchanged and **healthy**. Staging app unchanged. No `fail:` / `Invalid column` in the startup log, 0 restarts. Scan override on (`AzureOpenAI` / `true`); `FORCE_XAF` unset. `soffice --version` → LibreOffice 26.8.3.1. Disk 53% (132 GB free).
- **Fix**: Recreate **prod app only**.
- **Prevent**: Keep the scan override in the prod `-f` chain. A LAN LoginPage check started during recreate can fail while the app is still starting; retry after host poll returns 200.
- **Skill**: setup-docker-engine

### 2026-12-29 — Hub latest recreate on `10.100.128.26` prod only (`1.0.0.1325`)

- **Symptom**: Deploy newest Docker Hub `webapia/visa2026:latest` to Ubuntu prod.
- **Try**: SSH `visa2026-onprem-26`. Pull `app`, then `up -d --force-recreate --no-deps app`, using the three `-f` files. Did **not** recreate staging (still Created `2026-10-08T05:34:08Z`). Did **not** set `FORCE_XAF_DB_UPDATE`. Hub `latest` and tag `1.0.0.1325` matched commit `b0a16b16`. Production had been on `1.0.0.1324`.
- **Test**: LoginPage 200 from the server and the LAN. Digest `sha256:d3fbfab5e373` equals tag `1.0.0.1325`; it replaced `sha256:aa02758e4bc6` (`1.0.0.1324`). Module assembly `1.0.0.1325`. Postgres container unchanged and **healthy**. Staging app unchanged. No `fail:` / `Invalid column` in the startup log, 0 restarts. Scan override on (`AzureOpenAI` / `true`); `FORCE_XAF` unset. `soffice --version` → LibreOffice 26.8.3.1. Disk 54% (131 GB free). Host poll 5.
- **Fix**: Recreate **prod app only**.
- **Prevent**: Keep the scan override in the prod `-f` chain. Wait for host LoginPage 200 before the LAN check.
- **Skill**: setup-docker-engine