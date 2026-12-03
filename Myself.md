# GAMEPLAY REFINEMENT & QUALITY DEVELOPMENT PROGRAM
# THE LAST SASAK: UNKNOWN LAND

**Dokumen:** Post-Remake Development Roadmap v1.0  
**Studio:** Kasantara Studio  
**Project:** The Last Sasak: Unknown Land  
**Engine:** Unity 6000.3.23f1  
**Platform:** Windows PC — Single Player  
**Source of Truth:** `Re-make.md` — Master Design Bible v4.4  
**Previous Implementation Tracker:** `REMAKE_TRACKER.md`  
**Codebase Baseline:** `AUDIT_FOR_AI.txt` + Live Unity Project  
**Target Demo:** 10 Januari 2027  
**Development Stage:** Gameplay Refinement, Balance, Playtesting & Production Quality

---

# 0. DOCUMENT PURPOSE & DEVELOPMENT PHILOSOPHY

## 0.1 Purpose

Dokumen ini merupakan roadmap pengembangan setelah seluruh task dalam Remake Tracker selesai diimplementasikan.

Remake Tracker sebelumnya berfokus pada:

- Pembangunan fondasi arsitektur.
- Implementasi sistem gameplay.
- Pembuatan ScriptableObject.
- Player combat systems.
- Enemy AI.
- Boss mechanics.
- World generation.
- Progression dan economy.
- UI, input, dan accessibility.
- Scene dan prefab integration.
- Editor tooling.
- Automated quality gates.
- Performance testing infrastructure.

Tahap selanjutnya memiliki tujuan yang berbeda.

**Kita tidak lagi berfokus pada seberapa banyak sistem berhasil dibuat. Kita berfokus pada seberapa baik seluruh sistem tersebut bekerja sebagai satu pengalaman bermain.**

Program ini harus memastikan:

1. Player movement terasa responsif dan natural.
2. Setiap serangan memiliki bobot dan karakter yang jelas.
3. Parry dan Dodge terasa adil sekaligus memuaskan.
4. Enemy AI menghasilkan tekanan yang menarik, bukan sekadar mengejar pemain.
5. Setiap archetype mempunyai peran yang jelas.
6. Keris dan Kujang mempunyai identitas gameplay yang berbeda.
7. Build progression menghasilkan perubahan perilaku combat.
8. Setiap encounter memiliki tujuan desain.
9. Setiap zona memiliki ritme dan perkembangan kesulitan.
10. Patih Wanara menjadi boss yang menarik untuk dipelajari.
11. Visual, audio, animation, camera, dan UI saling mendukung.
12. Level 1 terasa sebagai pengalaman lengkap, bukan kumpulan fitur yang disambungkan.

## 0.2 Hubungan dengan Remake Tracker

Dokumen ini tidak menggantikan Remake Tracker.

Remake Tracker tetap menjadi catatan implementasi sistem awal.

Program ini merupakan tahap lanjutan dengan task ID baru:

`GPR-00 sampai GPR-09`

GPR berarti **Gameplay Refinement Program**.

Gunakan dua dokumen secara bersamaan:

| Dokumen | Tanggung Jawab |
|---|---|
| `Re-make.md` | Aturan desain dan spesifikasi utama |
| `REMAKE_TRACKER.md` | Riwayat implementasi Phase 0–9 |
| `GAMEPLAY_REFINEMENT_ROADMAP.md` | Tahap refinement dan polish |
| `OWNERSHIP_MAP.md` | Kepemilikan sistem dan batas tanggung jawab |
| `AUDIT_FOR_AI.txt` | Snapshot codebase dan project inventory |
| `GAMEPLAY_TUNING_LOG.md` | Riwayat perubahan nilai gameplay |
| `PLAYTEST_REPORTS/` | Hasil pengujian gameplay |

Jangan mengulang task lama kecuali hasil audit membuktikan bahwa implementasinya bermasalah.

## 0.3 Final Development Philosophy

Seluruh development mengikuti urutan:

**Audit → Measure → Analyze → Design → Implement → Playtest → Tune → Validate → Lock**

Artinya:

- Jangan mengubah statistik tanpa alasan.
- Jangan menambahkan efek tanpa tujuan gameplay.
- Jangan memperbaiki sesuatu berdasarkan asumsi AI semata.
- Jangan membuat fitur paralel ketika fitur lama masih dapat diperbaiki.
- Jangan mengubah sistem yang sudah stabil hanya demi membuat arsitektur terlihat lebih kompleks.
- Jangan menyatakan fitur selesai sebelum diuji dalam Unity.
- Jangan menganggap Automated Test sebagai pengganti pengujian pemain manusia.

## 0.4 Definisi Status

Gunakan status berikut untuk seluruh task.

| Status | Makna |
|---|---|
| NOT STARTED | Belum dikerjakan |
| AUDITING | Sedang diperiksa |
| DESIGN REVIEW | Analisis dan rancangan sedang dibuat |
| IMPLEMENTING | Perubahan sedang dikerjakan |
| INTEGRATING | Integrasi Unity sedang dilakukan |
| PLAYTESTING | Sedang diuji secara langsung |
| TUNING | Sedang disesuaikan |
| BLOCKED | Ada blocker |
| READY FOR REVIEW | Sudah siap diperiksa |
| PASSED | Quality Gate berhasil dilewati |
| DEFERRED | Sengaja ditunda dengan alasan jelas |

Status `IMPLEMENTED` tidak sama dengan `PASSED`.

Setiap task hanya boleh ditandai `PASSED` apabila seluruh kriteria kelulusannya terpenuhi.

---

# 1. GLOBAL DEVELOPMENT STRUCTURE

## 1.1 Phase Overview

Program ini memiliki sepuluh phase utama.

| Phase | Nama | Fokus |
|---|---|---|
| GPR-00 | Project Re-Audit & Baseline Verification | Audit seluruh project |
| GPR-01 | Gameplay Instrumentation & Test Environment | Pengukuran dan testing |
| GPR-02 | Player Combat Feel Refinement | Movement dan combat feel |
| GPR-03 | Weapon Identity & Balance Refinement | Keris dan Kujang |
| GPR-04 | Enemy Intelligence & Encounter Refinement | Enemy AI dan horde combat |
| GPR-05 | Boss Encounter Refinement | Patih Wanara |
| GPR-06 | Build Diversity & Progression Refinement | Jampi, Stamps, Anomaly, Draft |
| GPR-07 | Run Pacing & World Design Refinement | Level 1 dan procedural encounters |
| GPR-08 | Presentation, UX, Audio & Narrative Polish | Pengalaman keseluruhan |
| GPR-09 | Final Quality Assurance & Release Readiness | Validasi final dan demo |

## 1.2 Dependency Structure

```text
GPR-00 — Re-Audit
    |
    v
GPR-01 — Instrumentation & Testing Environment
    |
    v
GPR-02 — Player Combat Feel
    |
    v
GPR-03 — Weapon Identity & Balance
    |
    v
GPR-04 — Enemy Intelligence & Encounters
    |
    v
GPR-05 — Boss Refinement
    |
    v
GPR-06 — Build Diversity & Progression
    |
    v
GPR-07 — Run Pacing & World Design
    |
    v
GPR-08 — Presentation, UX & Narrative
    |
    v
GPR-09 — Final QA & Release
```

Beberapa pekerjaan dapat berjalan paralel apabila tidak mengubah file atau authority yang sama.

Contoh:

- Audio analysis dapat berjalan ketika player combat sedang diperhalus.
- Narrative writing dapat berjalan saat enemy AI sedang diuji.
- HUD visual review dapat berjalan ketika progression sedang diaudit.

Namun, perubahan statistik senjata tidak boleh dilakukan secara paralel oleh dua agent tanpa koordinasi.

## 1.3 Development Priority

Prioritas pekerjaan:

**Critical**

- Combat responsiveness.
- Input reliability.
- Damage fairness.
- Weapon balance.
- Enemy encounter fairness.
- Boss readability.
- Progression correctness.

**High**

- Build diversity.
- Run pacing.
- Enemy behavior variation.
- Camera feedback.
- Animation synchronization.

**Medium**

- HUD refinement.
- Accessibility refinement.
- Audio layering.
- Environmental storytelling.
- Narrative presentation.

**Optional**

- Additional visual variations.
- Decorative animations.
- Additional non-essential environmental details.
- Features yang termasuk P2 tetapi belum dibutuhkan untuk demo utama.

---

# PHASE GPR-00 — PROJECT RE-AUDIT & BASELINE VERIFICATION

**Objective:** Memastikan implementasi Remake Tracker benar-benar berfungsi dan menentukan kondisi awal sebelum refinement.

Tidak boleh langsung melakukan tuning sebelum mengetahui kondisi project yang sebenarnya.

## GPR-00.1 — Source of Truth Audit

**Task:** Periksa konsistensi seluruh dokumentasi.

Target:

- `Re-make.md`
- Remake Tracker
- `OWNERSHIP_MAP.md`
- `AUDIT_FOR_AI.txt`
- `.cursorrules`
- Existing tuning assets
- Quality Gate reports

Aktivitas:

1. Pastikan Master Design Bible v4.4 tersedia.
2. Pastikan seluruh agent mengetahui urutan prioritas dokumen.
3. Identifikasi task Remake Tracker yang belum benar-benar diuji.
4. Identifikasi task yang baru selesai secara code implementation.
5. Identifikasi task dengan catatan wiring manual yang belum dilaksanakan.
6. Identifikasi task yang mempunyai status atau catatan bertentangan.
7. Update footer Remake Tracker yang masih menyatakan Phase 1 underway.
8. Pisahkan implementasi yang sudah terverifikasi dari implementasi yang belum terverifikasi.

**Output:**

`GPR_AUDIT/01_DOCUMENT_STATUS.md`

## GPR-00.2 — Unity Project Health Audit

Periksa kondisi Unity project.

Target:

- Unity compilation.
- Assembly Definitions.
- Package dependencies.
- Script GUID.
- Prefab references.
- Scene references.
- Missing scripts.
- Missing assets.
- Missing materials.
- Missing animation clips.
- Missing audio references.
- Duplicate managers.
- Duplicate gameplay authorities.

Periksa seluruh scene utama:

- MainMenu.
- Hub.
- EndlessArena.
- Level1_VerticalSlice.

Periksa prefab utama:

- Player.
- Player_Canonical.
- Enemy_Melee.
- Enemy_Charger.
- Enemy_Ranged.
- Enemy_Elite.
- Boss_Placeholder.
- WindWave_Projectile.
- Concrete_Projectile.
- XP Gem.
- Greed Bell.
- Interactable prefabs.

Aturan:

- Jangan melakukan redesign.
- Jangan mengganti GUID.
- Jangan menghapus asset hanya karena tidak sedang digunakan.
- Jangan membuat duplicate component untuk memperbaiki missing reference.
- Laporkan setiap masalah sebelum melakukan perubahan.

**Output:**

`GPR_AUDIT/02_UNITY_PROJECT_HEALTH.md`

## GPR-00.3 — Gameplay Runtime Audit

Jalankan setiap scene utama secara langsung.

Uji:

- Main Menu → Hub.
- Hub → Run.
- Run initialization.
- Player movement.
- Attack.
- Dash.
- Parry.
- Enemy spawning.
- Enemy attack.
- Damage receiving.
- Enemy death.
- XP collection.
- Level-Up Draft.
- Vendor.
- Greed Bell.
- Boss spawning.
- Boss defeat.
- Death flow.
- Victory flow.
- Return to Hub.
- Save persistence.

Catat:

- Fitur yang berhasil.
- Fitur yang gagal.
- Fitur yang hanya berjalan dengan fallback.
- Fitur yang mempunyai bug.
- Fitur yang belum mempunyai visual final.
- Fitur yang belum mempunyai audio.
- Fitur yang belum terhubung ke gameplay sebenarnya.

**Output:**

`GPR_AUDIT/03_RUNTIME_VALIDATION.md`

## GPR-00.4 — Baseline Build

Buat satu build khusus untuk pengujian.

Nama yang disarankan:

`TLS_Baseline_0.1.0`

Catat:

- Build configuration.
- Unity version.
- Target resolution.
- Quality settings.
- Hardware.
- Graphics API.
- Average FPS.
- 1% low FPS.
- Loading time.
- Runtime exceptions.
- Player control issues.

Simpan build baseline dan jangan menimpanya ketika tuning dimulai.

## GPR-00.5 — Refinement Risk Register

Catat potensi masalah arsitektur atau gameplay.

Contoh:

| ID | Risiko | Severity | Tindakan |
|---|---|---|---|
| RISK-001 | Keris dan Kujang berpotensi tidak seimbang | High | GPR-03 |
| RISK-002 | Horde terasa monoton | High | GPR-04 |
| RISK-003 | Boss patterns kurang bervariasi | High | GPR-05 |
| RISK-004 | Build diversity terbatas | High | GPR-06 |
| RISK-005 | Run terasa monoton | High | GPR-07 |
| RISK-006 | Placeholder presentation | Medium | GPR-08 |

Tambahkan semua temuan nyata dari hasil runtime audit.

### GPR-00 Quality Gate

Phase dinyatakan PASSED apabila:

- [ ] Seluruh sumber dokumentasi sudah diperiksa.
- [ ] Project berhasil dikompilasi.
- [ ] Tidak ada missing reference kritis.
- [ ] Scene utama dapat dijalankan.
- [ ] Prefab inti telah diaudit.
- [ ] Existing ownership masih sesuai.
- [ ] Baseline build tersedia.
- [ ] Runtime validation report tersedia.
- [ ] Refinement risk register tersedia.

---

# PHASE GPR-01 — GAMEPLAY INSTRUMENTATION & TEST ENVIRONMENT

**Objective:** Membuat proses evaluasi gameplay berbasis data, bukan perasaan atau tebakan.

Sebelum memperbaiki gameplay, kita harus mampu mengukur apa yang terjadi di dalam permainan.

## GPR-01.1 — Gameplay Testing Environment

Siapkan lingkungan khusus untuk pengujian.

Scene yang direkomendasikan:

`Assets/_Project/Scenes/Testing/`

Scene:

1. `PlayerMovementTest`
2. `PlayerCombatTest`
3. `EnemyBehaviorTest`
4. `WeaponBalanceTest`
5. `AnomalyTest`
6. `BossPatternTest`
7. `EncounterStressTest`
8. `ProgressionTest`

Scene testing tidak boleh merusak scene produksi.

Setiap scene mempunyai tujuan yang spesifik.

Contoh:

**PlayerCombatTest**

Harus memungkinkan pengujian:

- Combo.
- Hitbox.
- Damage.
- Poise.
- Hitstop.
- Parry.
- Dodge.
- Counter.
- Attack cancellation.

Sediakan Dummy Target dengan HP dan Poise yang dapat diatur.

Dummy tidak boleh menjadi sistem damage authority alternatif.

## GPR-01.2 — Combat Metrics

Buat alat untuk mencatat data combat.

Metrik yang harus dapat dikumpulkan:

**Player Metrics**

- Total attacks.
- Successful attacks.
- Missed attacks.
- Attack cancellation.
- Dash count.
- Perfect Dodge count.
- Failed Dodge count.
- Perfect Parry count.
- Normal Guard count.
- Failed Parry count.
- Counter Opportunity created.
- Counter Opportunity executed.
- Counter Opportunity expired.
- Damage received.
- Healing received.
- Total damage dealt.
- Time spent attacking.
- Time spent moving.
- Time spent in defensive states.

**Enemy Metrics**

- Damage received.
- Damage dealt.
- Time alive.
- Time spent approaching.
- Time spent repositioning.
- Number of successful attacks.
- Number of interrupted attacks.
- Stagger events.
- Death causes.

**Encounter Metrics**

- Total duration.
- Enemy count.
- Total spawned enemies.
- Active enemy peak.
- Simultaneous attack count.
- Projectile peak.
- Player damage received.
- Encounter completion time.
- Encounter failure count.

**Boss Metrics**

- Total fight duration.
- Phase transition time.
- Damage dealt per phase.
- Damage received per phase.
- Pattern execution count.
- Parry success rate.
- Dodge success rate.
- Failed defensive actions.
- Punish window utilization.
- Remaining player HP.

Data harus tersedia untuk dibaca setelah encounter selesai.

## GPR-01.3 — Debug HUD

Buat debug-only HUD.

Informasi yang dapat ditampilkan:

- Player State.
- Current Action.
- ActionProgress.
- Current Weapon.
- Current Combo Step.
- Current AttackID.
- Dash State.
- Parry State.
- Counter Opportunity Timer.
- Player HP.
- Shield HP.
- Current Enemy Count.
- Attack Token Usage.
- Active Projectiles.
- Current Zone.
- RunSeed.
- GeneratorVersion.
- FPS.

Debug HUD harus dapat dimatikan.

Jangan memasukkan seluruh informasi developer ke HUD produksi.

## GPR-01.4 — Reproducible Test Scenarios

Gunakan deterministic seed architecture dari T-82.

Siapkan beberapa test scenario yang selalu menghasilkan kondisi pengujian sama.

Contoh:

| Test ID | Scenario |
|---|---|
| TEST-001 | One Komodo versus Player |
| TEST-002 | One Babirusa versus Player |
| TEST-003 | One Orangutan versus Player |
| TEST-004 | 15 Ordinary Enemies |
| TEST-005 | 30 Ordinary Enemies |
| TEST-006 | One Rust Bear |
| TEST-007 | One Boss |
| TEST-008 | 30 Ordinary + One Elite |
| TEST-009 | Maximum Projectile Stress |
| TEST-010 | Maximum XP Gem Stress |

Setiap pengujian harus dapat diulang.

## GPR-01.5 — Playtest Documentation

Buat direktori:

```text
GPR_DOCUMENTATION/
├── Audit/
├── Tuning/
├── Playtests/
├── Balance/
├── Encounters/
├── Builds/
├── Bugs/
└── Release/
```

Dokumen penting:

- `GAMEPLAY_TUNING_LOG.md`
- `PLAYER_FEEL_REPORT.md`
- `WEAPON_BALANCE_REPORT.md`
- `ENEMY_BEHAVIOR_REPORT.md`
- `BOSS_BALANCE_REPORT.md`
- `BUILD_DIVERSITY_REPORT.md`
- `RUN_PACING_REPORT.md`
- `PLAYTEST_SUMMARY.md`

### GPR-01 Quality Gate

- [ ] Testing scenes tersedia.
- [ ] Debug HUD berjalan.
- [ ] Combat metrics dapat dikumpulkan.
- [ ] Encounter metrics dapat dikumpulkan.
- [ ] Test scenario dapat diulang.
- [ ] Data dapat diekspor.
- [ ] Debug tools tidak mengubah gameplay produksi.
- [ ] Baseline data tersimpan.

---

# PHASE GPR-02 — PLAYER COMBAT FEEL REFINEMENT

**Objective:** Membuat karakter terasa responsif, memiliki bobot, serta nyaman dikendalikan dalam seluruh situasi combat.

Ini adalah salah satu phase terpenting.

Jangan memperbaiki visual attack terlebih dahulu apabila gerakan dan action timing masih belum terasa benar.

## GPR-02.1 — Player Movement Refinement

Target utama:

- `PlayerMotor`
- `PlayerFacingController`
- `PlayerInputReader`
- `PlayerAnimationController`
- `PlayerMovementConfig`

### A. Movement Responsiveness

Uji:

- Jalan maju.
- Jalan mundur.
- Strafe kiri dan kanan.
- Gerakan diagonal.
- Perubahan arah cepat.
- Gerakan ketika membidik musuh.
- Gerakan ketika musuh berada dekat.
- Gerakan ketika kamera mengikuti player.

Baseline Bible:

| Parameter | Baseline |
|---|---:|
| Top Speed | 7.5 m/s |
| Acceleration | 0.05 s |
| Deceleration | 0.06 s |
| Gravity | -9.81 m/s² |
| Max Slope | 45° |
| Jump | Disabled |

Nilai tersebut merupakan baseline testing, bukan angka yang harus dipertahankan apabila hasil pengujian menunjukkan masalah.

### B. Movement Quality

Evaluasi:

1. Apakah karakter terasa terlalu licin?
2. Apakah perubahan arah terlalu instan?
3. Apakah karakter dapat bergerak dengan nyaman ketika menghadapi banyak musuh?
4. Apakah gerakan mundur terasa natural?
5. Apakah pemain kesulitan melakukan reposition?
6. Apakah karakter sering terjebak di antara musuh?
7. Apakah gerakan terasa konsisten ketika frame rate berubah?

Jangan mengubah banyak parameter sekaligus.

Ubah satu kelompok parameter, lakukan test, simpan hasil, lalu lanjutkan.

### C. CharacterController Collision

Uji:

- Pilar.
- Dinding.
- Sudut ruangan.
- Obstacle.
- Slope.
- Celah sempit.
- Kerumunan musuh.
- Batas arena.

Pastikan tidak ada kondisi di mana pemain tersangkut secara permanen.

### D. Facing dan Aim

Uji:

- Mouse aiming 360°.
- Aim ketika bergerak.
- Aim ketika diam.
- Aim ketika dikelilingi musuh.
- Gamepad right stick.
- Dead zone.
- Aim assist.
- Target di belakang pemain.
- Perubahan target secara cepat.

Targetnya:

Gerakan dan serangan terasa terpisah tetapi tetap intuitif.

### E. Animation Movement

Periksa 2D Directional Blend Tree.

Pastikan:

- Forward animation benar.
- Backward animation benar.
- Side movement benar.
- Diagonal movement tidak terlihat aneh.
- Idle transition natural.
- Facing Direction tidak bertentangan dengan animasi.
- Animator tidak menyebabkan perubahan posisi gameplay.

**Output:**

`PLAYER_MOVEMENT_TUNING.md`

## GPR-02.2 — Keris Action Timeline Refinement

Target:

- `PlayerCombatController`
- `AttackComboSO`
- `ProceduralWeaponAnimator`
- `PlayerAnimationController`
- `MeleeSlashVfx`
- `HitboxController`

Keris adalah senjata utama yang digunakan untuk memvalidasi kualitas combat.

Uji setiap hit:

1. Attack input.
2. Startup.
3. Attack anticipation.
4. Hitbox activation.
5. Hit confirmation.
6. Hitstop.
7. Enemy reaction.
8. Recovery.
9. Combo transition.
10. Return to locomotion.

Setiap hit harus memiliki identitas.

Evaluasi:

- Apakah attack startup terlihat jelas?
- Apakah serangan terasa mengenai target?
- Apakah hitbox terlalu luas?
- Apakah senjata terlihat menembus target?
- Apakah hitstop terasa cukup?
- Apakah setiap combo step memiliki karakteristik tersendiri?
- Apakah finisher terasa lebih kuat?

Target Bible:

- Lima hit.
- Total action duration 1.65 detik.
- Base HP damage 18.
- Finisher multiplier 1.45x.
- Range 2.4 m.
- Attack angle 85°.
- Fifth-hit wind projectile range 4.5 m.

Jangan langsung menaikkan damage untuk membuat serangan terasa kuat. Prioritaskan timing, animation, sound, impact, dan hit reaction.

## GPR-02.3 — Action Commitment Refinement

Evaluasi seluruh action transition:

- Attack → Combo.
- Attack → Dash.
- Attack → Parry.
- Attack → Artifact.
- Dash → Attack.
- Parry → Counter.
- Dodge → Counter.
- Counter → Locomotion.

Pastikan setiap transisi mempunyai alasan desain.

Hal yang wajib diuji:

- Tidak ada serangan yang dapat dibatalkan terlalu mudah.
- Heavy Finisher tetap memiliki commitment.
- Input buffer tidak mengeksekusi serangan secara tidak sengaja.
- Tidak ada dua action yang berjalan sebagai authority bersamaan.
- Tidak ada action yang terkunci tanpa alasan.
- Player tidak merasa kehilangan kendali terlalu lama.

## GPR-02.4 — Dash Refinement

Baseline:

| Parameter | Value |
|---|---:|
| Dash Distance | 4.5 m |
| Duration | 0.28 s |
| I-Frames | 0.18 s |
| Reuse Lockout | 0.25 s |
| Buffer | 0.12 s |

Uji:

- Dash normal.
- Dash saat diam.
- Dash ketika bergerak.
- Dash diagonal.
- Dash menuju musuh.
- Dash menjauhi musuh.
- Dash melintasi shockwave.
- Dash menuju dinding.
- Dash di sudut pilar.
- Dash ketika terkena projectile.

Evaluasi:

- Apakah dash terasa terlalu jauh?
- Apakah dash terlalu cepat?
- Apakah 0.18 s I-Frames memberikan kesempatan yang cukup?
- Apakah collision menghentikan dash dengan benar?
- Apakah dash dapat digunakan untuk reposition?
- Apakah dash dapat digunakan untuk menghindari serangan tanpa memberikan Perfect Dodge palsu?

Perfect Dodge harus tetap mengikuti validasi threat geometry.

## GPR-02.5 — Parry Refinement

Baseline:

| Parameter | Value |
|---|---:|
| Startup | 0.03 s |
| Perfect Window | 0.12 s |
| Guard Window | 0.13 s |
| Whiff Recovery | 0.28 s |
| Counter Opportunity | 0.40 s |

Uji setiap jenis serangan:

- Komodo Bite.
- Babirusa Charge.
- Orangutan Projectile.
- Rust Bear Claw.
- Wanara Claw.
- Wanara Cinematic Claw.
- Unparryable attacks.
- Environmental hazards.

Periksa:

- Apakah timing terasa adil?
- Apakah Perfect Parry terlalu mudah?
- Apakah Normal Guard punya nilai yang cukup?
- Apakah feedback Perfect Parry jelas?
- Apakah pemain langsung mengerti mengapa Parry gagal?
- Apakah satu activation benar-benar memproses satu hit?
- Apakah Counter Opportunity mempunyai durasi yang terasa cukup?

Jangan membuat seluruh serangan bisa diparry hanya demi membuat mekanik lebih mudah.

Unparryable tetap merupakan bagian penting dari combat identity.

## GPR-02.6 — Counter Opportunity Refinement

Uji seluruh counter:

- Dodge Counter.
- Parry Counter.
- Cinematic Boss Counter.

Baseline multiplier:

| Counter | Multiplier |
|---|---:|
| Dodge | 1.50x |
| Parry | 1.60x |
| Cinematic Boss | 2.20x |

Uji:

- Counter berhasil dieksekusi.
- Counter tidak dieksekusi.
- Counter timer berakhir.
- Counter ketika ada serangan berikutnya.
- Counter ketika Boss berpindah state.
- Counter ketika pemain mengalami interrupt.

Counter harus terasa sebagai reward dari keterampilan pemain, bukan sekadar tombol tambahan.

## GPR-02.7 — Hitstop, Camera Trauma, dan Impact Feedback

Periksa:

- `HitstopScheduler`
- `CameraFeedbackController`
- `VFXController`
- `AudioDirector`
- `CombatFeedbackRouter`

Baseline hitstop:

- Light: 0.035 s.
- Finisher: 0.060 s.

Baseline camera trauma:

- Light Attack: 0.08.
- Heavy Finisher: 0.25.
- Standard Perfect Parry: 0.30.
- Cinematic Boss Parry: 0.60.
- Guard Break: 0.60.

Uji interaksi:

- Banyak musuh terkena serangan bersamaan.
- Serangan berat mengenai Elite.
- Parry projectile.
- Counter pada Boss.
- Hit ketika camera sudah menerima trauma.
- Repeated hits pada target yang sama.

Pastikan hitstop tidak menjadi global pause.

Pastikan camera shake tidak sampai mengganggu pembacaan telegraph.

Pastikan efek tidak menutupi posisi musuh dan player.

## GPR-02.8 — Combat Feedback Consistency

Buat tabel feedback final.

| Event | Animation | VFX | Audio | Camera |
|---|---|---|---|---|
| Light Hit | Short hit reaction | White flash | Material impact | Minimal |
| Heavy Hit | Strong reaction | Strong impact | Heavy impact | Medium |
| Critical | Critical reaction | Yellow-orange | Accent | Optional |
| Perfect Parry | Defensive reaction | Parry burst | Defensive cue | Strong |
| Guard | Guard reaction | Guard effect | Guard cue | Mild |
| Guard Break | Stagger | Break VFX | Break accent | Strong |
| Cinematic Parry | Cinematic animation | Gold resonance | Unique cue | Zoom + trauma |

## GPR-02.9 — Player Survivability Audit

Base HP:

`100`

Direct damage grace:

`0.45 s`

Environmental tick:

`0.75 s`

Uji:

- Dua serangan pada frame yang sama.
- Beberapa serangan dalam satu grace period.
- Shield aktif.
- Shield habis.
- Dash I-Frames.
- Damage lingkungan.
- Damage projectile.
- Damage ketika mati.
- Damage ketika sedang transition state.

Pastikan damage tidak melewati DamageResolver atau PlayerHealthComponent.

### GPR-02 Quality Gate

- [ ] Movement nyaman dan konsisten.
- [ ] Facing dan aiming dapat diandalkan.
- [ ] Attack timeline sinkron dengan animation.
- [ ] Lima-hit Keris berjalan natural.
- [ ] Combo buffering dapat diandalkan.
- [ ] Dash tidak menembus obstacle.
- [ ] Perfect Dodge tidak diberikan di ruang kosong.
- [ ] Parry classification benar.
- [ ] Counter Opportunity bekerja dengan benar.
- [ ] Hitstop dan camera feedback tidak mengganggu.
- [ ] Semua combat feedback dapat dibedakan.
- [ ] Player damage queue tetap benar.
- [ ] Tidak ada input loss yang tidak disengaja.

---

# PHASE GPR-03 — WEAPON IDENTITY & BALANCE REFINEMENT

**Objective:** Membuat setiap senjata mempunyai identitas, kekuatan, kelemahan, dan situasi penggunaan yang jelas.

## GPR-03.1 — Weapon Statistical Audit

Mulai dengan mengaudit data yang sudah ada.

| Parameter | Keris | Kujang |
|---|---:|---:|
| Base HP Damage | 18 | 34 |
| Base Poise Damage | 12 | 32 |
| Critical Chance | 15% | 10% |
| Critical Multiplier | 1.50x | 1.60x |
| Attack Range | 2.4 m | 3.1 m |
| Attack Angle | 85° | 180° |
| Combo Hits | 5 | 3 |
| Combo Duration | 1.65 s | 1.75 s |
| Finisher | Wind Projectile | Ground Slam |
| Finisher Range | 4.5 m | 2.8 m radius |

Kaji seluruh parameter dan implementasi runtime.

Periksa apakah angka yang digunakan runtime sama dengan data ScriptableObject.

Jangan mengasumsikan data editor otomatis sama dengan hasil damage aktual.

## GPR-03.2 — Actual Weapon DPS Testing

Lakukan pengukuran:

1. Theoretical DPS.
2. Actual single-target DPS.
3. Actual multi-target damage.
4. Damage per combo.
5. Damage per active second.
6. Damage per full action cycle.
7. Poise damage per combo.
8. Finisher value.
9. Hit consistency.
10. Missed attack rate.

Pengujian harus memakai Dummy Target dan enemy aktual.

Lakukan pengujian pada:

- Ordinary enemy.
- Elite.
- Boss.
- Moving target.
- Multiple targets.

Bandingkan hasilnya.

Jangan menyamakan theoretical DPS dengan actual encounter performance.

## GPR-03.3 — Keris Identity Refinement

Keris harus menjadi:

**Precision-Oriented Weapon.**

Keunggulan:

- Cepat.
- Mudah mengatur target.
- Single-target pressure.
- Combo fleksibel.
- Finisher projectile.
- Mendukung interaksi elemental.

Kaji:

- Kejelasan setiap hit.
- Waktu combo.
- Cancel window.
- Lunge behavior.
- Attack coverage.
- Fifth-hit payoff.
- Hitbox consistency.

Pastikan Keris tidak kehilangan identitas ketika upgrade damage meningkat.

## GPR-03.4 — Kujang Identity Refinement

Kujang harus menjadi:

**Heavy Crowd-Control Weapon.**

Keunggulan:

- Coverage luas.
- Poise damage tinggi.
- Finisher AoE.
- Crowd clearing.
- Strong commitment.

Kaji:

- Apakah 180° coverage terlalu luas?
- Apakah 3.1 m range terlalu dominan?
- Apakah ground slam terlalu mudah mengenai seluruh kelompok?
- Apakah recovery sesuai dengan kekuatannya?
- Apakah Kujang tetap mempunyai kelemahan nyata?
- Apakah pemain mendapat alasan memilih Keris untuk pertarungan tertentu?

Kujang tidak boleh menang dalam seluruh kategori hanya karena mempunyai range dan AoE lebih besar.

Catatan: Bible memasukkan Kujang sebagai P2. Jika implementasinya sudah ada lebih awal, pengujian tetap boleh dilakukan, tetapi polish dan scope-nya tidak boleh mengganggu target utama P1.

## GPR-03.5 — Hitbox and Spatial Accuracy

Uji:

- Attack angle.
- Attack range.
- Target filtering.
- Multi-target hit.
- Hit Registry.
- AttackInstanceID.
- Repeated collision callback.
- Attack lunge.
- Projectile collision.
- Finisher AoE.

Pastikan satu target tidak menerima duplicate damage dari satu attack instance.

## GPR-03.6 — Weapon Upgrade Scaling

Uji weapon level 1 sampai 7.

Buat progression table:

| Level | Damage | Poise | Range | Other Effect |
|---|---|---|---|---|
| Lv.1 | Baseline | Baseline | Baseline | Base weapon |
| Lv.2 | Existing SO | Existing SO | Existing SO | Existing effect |
| Lv.3 | Existing SO | Existing SO | Existing SO | Existing effect |
| Lv.4 | Existing SO | Existing SO | Existing SO | Existing effect |
| Lv.5 | Existing SO | Existing SO | Existing SO | Existing effect |
| Lv.6 | Existing SO | Existing SO | Existing SO | Existing effect |
| Lv.7 | Existing SO | Existing SO | Existing SO | Evolution requirement |

Gunakan efek dan nilai yang benar-benar tersedia pada database.

Jangan menciptakan upgrade baru sebelum mengaudit seluruh catalog.

Tujuannya adalah mengetahui apakah progression terasa bertahap atau mempunyai lonjakan kekuatan yang tidak wajar.

## GPR-03.7 — Weapon Balance Decision

Setiap perubahan harus mencatat:

- Nilai sebelumnya.
- Nilai baru.
- Alasan.
- Test scenario.
- Hasil DPS.
- Hasil Poise.
- Dampak terhadap enemy.
- Dampak terhadap Boss.
- Keputusan final.

### GPR-03 Quality Gate

- [ ] Keris memiliki identitas yang kuat.
- [ ] Kujang memiliki identitas yang berbeda.
- [ ] Actual DPS telah diukur.
- [ ] Multi-target value telah diuji.
- [ ] Poise damage telah diuji.
- [ ] Finisher mempunyai payoff yang jelas.
- [ ] Weapon upgrade scaling tidak merusak balance.
- [ ] Tidak ada duplicate damage.
- [ ] Tidak ada senjata yang menjadi pilihan terbaik untuk seluruh situasi.
- [ ] Weapon Balance Report tersedia.

---

# PHASE GPR-04 — ENEMY INTELLIGENCE & ENCOUNTER REFINEMENT

**Objective:** Membuat musuh terasa sebagai kelompok yang mempunyai fungsi, perilaku, dan hubungan taktis.

Ini adalah phase yang sangat penting untuk membuat Horde Combat tidak monoton.

## GPR-04.1 — Enemy Role Identity

Lakukan evaluasi kelima archetype.

### Acid Komodo Hatchling — Chaser

Role:

Fast close-range pressure.

Fokus:

- Mengejar.
- Menjaga tekanan jarak dekat.
- Mendorong pemain terus melakukan reposition.
- Memanfaatkan kesempatan ketika pemain terlalu fokus pada target lain.

Evaluasi:

- Movement speed.
- Turn rate.
- Approach distance.
- Bite timing.
- Knockback.
- Recovery.

Komodo tidak boleh hanya menjadi enemy dengan HP rendah yang terus berjalan menuju player.

### Saw-Backed Babirusa — Charger

Role:

Directional space denial.

Fokus:

- Membatasi jalur gerakan.
- Menghukum posisi yang buruk.
- Memaksa pemain membaca telegraph.
- Memberikan kesempatan untuk memanfaatkan lingkungan.

Evaluasi:

- Telegraph 0.70 s.
- Charge speed.
- Charge distance.
- Collision.
- Pillar interaction.
- Stun 2.0 s.
- Recovery.

Charge harus terasa sebagai serangan terarah, bukan gerakan NPC yang tidak terkendali.

### Concrete Orangutan — Ranged

Role:

Ranged pressure.

Fokus:

- Membuat pemain tidak bisa diam di satu tempat.
- Mengubah keputusan positioning.
- Memberikan target prioritas.
- Memberikan kesempatan projectile reflection.

Evaluasi:

- Firing distance.
- Position selection.
- Telegraph 0.60 s.
- Projectile speed.
- Projectile lifetime 4.0 s.
- Projectile visibility.
- Attack frequency.
- Target acquisition.

Ranged enemy tidak boleh terus-menerus menembak hingga pemain kehilangan kesempatan membaca situasi.

### Rust Bear — Elite Tank

Role:

Heavy pressure and Poise challenge.

Fokus:

- Menguasai ruang.
- Memaksa pemain mengamati serangan.
- Menjadi target prioritas.
- Menguji kemampuan Parry dan Dodge.

Evaluasi:

- 260 HP.
- 120 Poise.
- 18 base damage.
- 0.65 s Claw telegraph.
- 3 s Stun.
- 4 s Poise recovery delay.
- 15 Poise/s recovery.
- Hitstun resistance.

Pastikan Rust Bear memang terasa berbeda dari ordinary enemies.

### Patih Wanara

Dikerjakan khusus di GPR-05.

## GPR-04.2 — Enemy Movement Quality

Audit:

- `EnemyBrain`
- `EnemyMovement`
- `CrowdSeparationSteering`
- `NavMeshAgent`
- `EnemyArchetypeBehaviour`

Uji:

- Mengikuti player.
- Mengelilingi player.
- Menghindari obstacle.
- Menghindari crowd jam.
- Mengatur jarak.
- Mengambil posisi serang.
- Reposition setelah token ditolak.
- Berpindah target jika perlu.

Musuh tidak boleh terlihat seperti antrean NPC yang bergerak menuju satu titik.

Namun, jangan membuat musuh terlalu pintar hingga tekanan menjadi tidak adil.

## GPR-04.3 — Attack Token Behavior

Baseline:

- Maksimum 2 ordinary attackers.
- Grant interval 0.35 s.
- Maksimum 1 Elite/Boss attacker.
- Maksimum 1 ordinary minion selama Elite/Boss attack.

Uji:

- Musuh meminta token.
- Musuh ditolak.
- Musuh reposition.
- Musuh menyerang.
- Musuh terkena interrupt.
- Musuh mati.
- Musuh kembali ke pool.
- Token dilepas.

Periksa apakah token digunakan secara efektif.

Jangan sampai dua attacker selalu menyerang dari arah yang sama, atau terus menyerang dalam pola yang mudah diprediksi.

## GPR-04.4 — Horde Synergy Design

Gunakan kombinasi archetype yang sudah ada.

Contoh encounter:

| Encounter | Komposisi | Tujuan |
|---|---|---|
| ENC-A | Komodo ×5 | Mengajarkan crowd positioning |
| ENC-B | Komodo ×3 + Babirusa ×2 | Menguji awareness dan directional threat |
| ENC-C | Komodo ×3 + Orangutan ×2 | Menguji pergerakan dan ranged pressure |
| ENC-D | Babirusa ×2 + Orangutan ×2 | Menguji telegraph dan ruang gerak |
| ENC-E | Komodo ×5 + Orangutan ×2 | Menguji target priority |
| ENC-F | Rust Bear + Komodo ×4 | Menguji Elite pressure dan minion |
| ENC-G | Rust Bear + Komodo + Orangutan | Menguji ancaman campuran |

Komposisi ini merupakan test candidates.

Jumlah dan komposisi final harus disesuaikan dengan EncounterComposition assets, batas population, serta hasil playtest.

Setiap encounter harus memiliki satu tujuan utama.

Jangan membuat komposisi hanya berdasarkan jumlah musuh.

## GPR-04.5 — Crowd Pressure Refinement

Uji:

- 15 ordinary enemies.
- 25 ordinary enemies.
- 30 ordinary enemies.
- 35 ordinary enemies.
- 50 active enemies.
- 30 ordinary + one Elite.

Amati:

- Body trapping.
- Soft separation.
- Attack token distribution.
- Player escape routes.
- Enemy clustering.
- Telegraph overlap.
- Ranged projectile density.
- Damage frequency.

Tidak boleh ada body-contact damage.

Crowd harus menghasilkan tekanan melalui posisi dan ancaman nyata.

## GPR-04.6 — Encounter Variety

Audit chunk dan encounter definitions.

Kelompokkan encounter:

- Combat.
- Exploration.
- Treasure.
- Hazard.
- Recovery.
- Elite.
- BossApproach.

Tentukan encounter mana yang:

- Mengajarkan mekanik.
- Menguji kemampuan.
- Memberikan reward.
- Meningkatkan tekanan.
- Memberikan waktu recovery.
- Menjadi variasi di antara combat berat.

Jangan membuat seluruh room hanya menjadi arena untuk membunuh musuh.

## GPR-04.7 — Enemy Feedback

Periksa:

- Hit reactions.
- Death animations.
- Poise feedback.
- Stun feedback.
- Telegraph.
- Spawn animation.
- Projectile impact.
- Environmental interaction.

Musuh harus memiliki reaksi yang mudah dibaca.

### GPR-04 Quality Gate

- [ ] Setiap archetype mempunyai peran.
- [ ] Enemy movement natural.
- [ ] Enemy tidak permanen bertumpuk.
- [ ] Attack Token digunakan dengan benar.
- [ ] Tidak ada body-contact damage.
- [ ] Crowd tidak mengunci pemain.
- [ ] Spawn tidak terlihat mendadak di depan pemain.
- [ ] Ranged enemies mempunyai target acquisition.
- [ ] Kombinasi archetype memberikan tekanan berbeda.
- [ ] Encounter tidak sekadar mengulang satu komposisi.
- [ ] Enemy Behavior Report tersedia.

---

# PHASE GPR-05 — PATIH WANARA BOSS ENCOUNTER REFINEMENT

**Objective:** Membuat pertarungan Patih Wanara menjadi salah satu bagian paling berkesan di Vertical Slice.

Boss tidak boleh hanya menjadi musuh dengan HP jauh lebih besar.

Boss harus menguji seluruh kemampuan yang telah dipelajari pemain.

## GPR-05.1 — Boss Identity Audit

Patih Wanara harus mempunyai karakteristik:

- Dominant.
- Aggressive.
- Dangerous.
- Recognizable.
- Heavy.
- Distinct from ordinary enemies.

Evaluasi:

- Silhouette.
- Model scale.
- Movement.
- Attack anticipation.
- Recovery animation.
- Phase transition.
- Sound identity.
- Arena presentation.

Pastikan pemain memahami bahwa Patih Wanara adalah ancaman utama.

## GPR-05.2 — Boss Health and Poise Balance

Baseline:

- HP: 1,400.
- Phase 2: 50% HP.
- Target fight duration: 90–150 seconds.

Uji pada tiga skill profiles:

**Beginner**

- Sering gagal Parry.
- Sering terkena attack.
- Damage uptime rendah.
- Kurang memahami pattern.

**Average**

- Mengerti sebagian besar telegraph.
- Bisa menggunakan Parry dan Dash.
- Sesekali melakukan counter.
- Damage uptime sedang.

**Skilled**

- Bisa membaca sebagian besar pattern.
- Konsisten Parry dan Dodge.
- Memanfaatkan punish window.
- Damage uptime tinggi.

Catat semua hasilnya.

Jangan mengatur Boss hanya agar cocok bagi pemain skilled.

## GPR-05.3 — Ground Slam Refinement

Baseline:

| Parameter | Value |
|---|---:|
| Telegraph | 0.75 s |
| Maximum Radius | 12 m |
| Ring Thickness | 1.2 m |
| Damage | 18 |
| Classification | Unparryable |

Uji:

- Visual ring.
- Expansion speed.
- Collision radius.
- Wave origin.
- Ring thickness.
- Active duration.
- Safe zone.
- Dash interaction.
- Arena boundary.

Visual dan collision harus selalu sinkron.

Pemain harus dapat memahami cara menghindari serangan.

Hindari serangan yang terlihat mengenai player tetapi tidak memberi damage, maupun sebaliknya.

## GPR-05.4 — Triple Claw Refinement

Baseline:

| Attack | Telegraph | Active | Recovery | Damage |
|---|---:|---:|---:|---:|
| Claw 1 | 0.55 s | 0.12 s | 0.25 s | 16 |
| Claw 2 | 0.45 s | 0.12 s | 0.25 s | 16 |
| Claw 3 | 0.65 s | 0.15 s | 0.50 s | 22 |

Claw 3 merupakan Cinematic Boss Parry Opportunity.

Uji:

- Attack sequencing.
- Telegraph uniqueness.
- Attack direction.
- Parry timing.
- Counter Opportunity.
- Boss recovery.
- Next attack transition.

Periksa apakah pemain mempunyai waktu yang cukup untuk melakukan counter dan kembali membaca ancaman berikutnya.

## GPR-05.5 — Pillar Sweep Refinement

Baseline:

| Parameter | Value |
|---|---:|
| Classification | Unparryable |
| Phase | Phase 2 |
| Arc | 180° |
| Telegraph | 0.85 s |
| Active | 0.25 s |
| Damage | 24 |
| Recovery | 1.6 s |

Uji:

- Pillar removal.
- Boss interaction.
- Sweep animation.
- Collision arc.
- Telegraph.
- Player escape routes.
- Guaranteed punish window.

Pastikan recovery terasa sebagai reward untuk pemain yang berhasil menghindari serangan.

## GPR-05.6 — Boss Pattern Sequencing

Buat boss sequence matrix.

Contoh:

| Sequence | Pattern | Purpose |
|---|---|---|
| BOSS-A | Triple Claw | Mengenalkan Parry |
| BOSS-B | Ground Slam | Menguji positioning |
| BOSS-C | Triple Claw | Menguji konsistensi Parry |
| BOSS-D | Ground Slam + reposition | Menguji movement |
| BOSS-E | Pillar Sweep | Menguji Phase 2 |
| BOSS-F | Mixed patterns | Menguji keseluruhan kemampuan |

Ini bukan daftar urutan final yang harus dipaksakan.

Rancang pattern selection yang tetap memberi variasi namun mempertahankan fairness dan tidak melanggar token serta hazard constraints.

## GPR-05.7 — Phase 2 Identity

Phase 2 harus terasa sebagai perubahan, bukan hanya pergantian warna atau peningkatan damage.

Pertimbangkan melalui implementasi yang sudah diizinkan:

- Attack sequencing berbeda.
- Pattern availability berbeda.
- Gerakan boss lebih agresif.
- Spacing berubah.
- Arena interaction lebih menonjol.
- Audio dan animation lebih intens.

Tidak perlu membuat boss menjadi terlalu cepat atau tidak terbaca.

## GPR-05.8 — Boss Punish Windows

Evaluasi:

- Setelah Claw 1.
- Setelah Claw 2.
- Setelah Claw 3.
- Setelah Ground Slam.
- Setelah Pillar Sweep.
- Setelah Guard Break.

Pastikan setiap punish window memiliki panjang yang sesuai dengan attack recovery dan player action timeline.

Tidak semua serangan harus memberi punish yang sama besar.

## GPR-05.9 — Boss Presentation

Periksa:

- Boss introduction.
- Health bar appearance.
- Phase indicator.
- Boss dialogue.
- Arena audio.
- Music intensity.
- Cinematic Parry.
- Phase transition presentation.
- Death animation.
- Victory feedback.

Pastikan presentation tidak mengambil kontrol pemain secara berlebihan.

### GPR-05 Quality Gate

- [ ] Boss fight mencapai target pengalaman yang ditentukan.
- [ ] Phase 1 dan Phase 2 terasa berbeda.
- [ ] Seluruh telegraph mudah dikenali.
- [ ] Ground Slam visual cocok dengan collision.
- [ ] Triple Claw memiliki sequencing yang natural.
- [ ] Cinematic Parry bekerja dengan benar.
- [ ] Pillar Sweep adil dan terbaca.
- [ ] Punish windows terasa memadai.
- [ ] Boss tidak dapat mati melewati phase gate.
- [ ] Beginner, Average, Skilled playtest tersedia.
- [ ] Boss Balance Report tersedia.

---

# PHASE GPR-06 — BUILD DIVERSITY & PROGRESSION REFINEMENT

**Objective:** Mengubah progression dari sekadar pertumbuhan statistik menjadi keputusan yang benar-benar memengaruhi cara bermain.

Ini adalah salah satu phase yang menentukan replay value.

## GPR-06.1 — Current Catalog Audit

Audit seluruh database:

- Weapon Definitions.
- AttackCombo Definitions.
- Jampi Definitions.
- Stamp Definitions.
- Weapon Evolutions.
- Anomaly Definitions.
- Artifact Definitions.
- Armor Definitions.
- Level-Up Draft Config.
- XP Progression Config.
- Dinar Economy Config.
- Drop Tables.

Buat database matrix.

| Data Category | Minimum Audit |
|---|---|
| Weapon | Damage, Poise, Range, Combo, Finisher |
| Jampi | Effect, Level, Compatibility, Rarity |
| Stamps | Slot, Effect, Compatibility |
| Anomaly | Mark, Tick, Disorder |
| Artifact | Activation, Cooldown, Payload |
| Armor | Slot, Affix, Stacking |
| Evolution | Requirement, Effect, Weapon |
| Draft | Weight, Validity, Reroll |

Jangan membuat asset database baru secara manual.

Gunakan Editor MenuItem yang sudah tersedia dalam project.

## GPR-06.2 — Build Identity Matrix

Gunakan catalog yang benar-benar tersedia.

Buat beberapa candidate build untuk diuji.

Contoh arah pengujian:

**Build A — Precision / Single Target**

- Keris.
- Angin Rinjani.
- Keris finisher.
- Relevant Stamp.
- Counter-oriented playstyle.

**Build B — Poise Break / Heavy Pressure**

- Kujang apabila termasuk scope build.
- Belerang.
- Stamp Penghancur.
- Gendang Beleq.
- Elite/Boss pressure.

**Build C — Elemental / Chain**

- Jampi berbasis Petir.
- Interaksi Mark.
- Disorder.
- Multi-target pressure.

**Build D — Sustain / Survival**

- Tirta Suci.
- Perisai Sasak.
- Relevant healing interactions.
- Defensive playstyle.

Semua ini merupakan hipotesis untuk pengujian, bukan penambahan Jampi atau fitur baru.

Jika catalog belum memiliki efek yang mendukung suatu build, dokumentasikan gap-nya alih-alih memalsukan hasil.

## GPR-06.3 — Jampi Refinement

Untuk setiap Jampi:

- Periksa efek level 1–5.
- Periksa kompatibilitas senjata.
- Periksa scaling.
- Periksa efek yang bertumpuk.
- Periksa synergy.
- Periksa Draft Weight.
- Periksa dampak terhadap combat.

Jampi harus memiliki alasan untuk dipilih.

Tidak semuanya harus memberikan damage tambahan.

Gunakan kategori:

- Damage.
- Poise.
- Movement.
- Survival.
- Utility.
- Elemental interaction.
- Weapon behavior.

Evaluasi apakah Jampi benar-benar terasa ketika digunakan.

## GPR-06.4 — Stamp Refinement

Baseline:

- Maksimum tiga slot.
- Pembelah.
- Penghancur.

Uji:

- Slot restriction.
- Compatibility.
- Duplicate effect.
- Damage scaling.
- Poise scaling.
- Interaction with weapon evolution.
- Vendor acquisition.
- Elite drop.

Pastikan Stamp tidak menjadi sekadar bonus angka yang tidak terasa.

## GPR-06.5 — Anomaly Interaction Refinement

Baseline:

**Bara**
- 6 HP/s.
- 4 s.
- Non-stacking.

**Petir**
- Maksimum empat target.
- 4.5 m search radius.
- 20% reduction per subsequent bounce.

**Belerang**
- +35% Poise Damage.

**Tirta Suci**
- +15% HP damage pada Wisha Karat.
- Disorder consumption heal 3 HP.
- Healing cooldown 2 s.

Uji:

- Mark application.
- Same-element refresh.
- Different-element Disorder.
- Lockout 3 s.
- Mark expiration.
- Pool reset.
- DoT continuation.
- Disorder area damage.
- Tirta healing cooldown.
- Multi-target chain interactions.

Pastikan Disorder terasa sebagai payoff, bukan proses tersembunyi di belakang angka damage.

Visual setiap elemen harus jelas dan dapat dibedakan.

## GPR-06.6 — Level-Up Draft Quality

Audit:

- Offer generation.
- Upgrade weights.
- Duplicate offers.
- Invalid offers.
- Maximum levels.
- Reroll.
- Eliminate.
- Guaranteed offers.
- Evolution compatibility.

Pertanyaan pengujian:

1. Apakah pemain mempunyai pilihan yang menarik?
2. Apakah pilihan sering tidak relevan dengan weapon yang digunakan?
3. Apakah pemain sering mendapatkan offer yang sudah tidak valid?
4. Apakah Reroll berguna?
5. Apakah Eliminate mempunyai nilai strategi?
6. Apakah pemain memahami efek upgrade sebelum memilih?
7. Apakah Guaranteed Jampi Draft berjalan dengan benar?

Draft harus terasa sebagai keputusan pemain, bukan sekadar tampilan level-up.

## GPR-06.7 — Anti-Bad-RNG Testing

Uji:

- Weapon Lv.7 tanpa required Jampi.
- Weapon Lv.7 dengan required Jampi.
- Player memiliki lebih dari satu weapon.
- Player mencapai Relic Altar.
- Player mencapai Relic Forge.
- Draft berhasil dibuka.
- Draft ditutup tanpa memilih.
- Save/load pada kondisi relevan.

Pastikan pemain tidak kehilangan kesempatan Evolution akibat RNG yang tidak adil.

## GPR-06.8 — Weapon Evolution Value

Keris Nagasasra Badai:

`Keris Lv.7 + Jampi Angin Rinjani`

Effect:

Chained lightning.

Kujang Kawah Merah:

`Kujang Lv.7 + Jampi Bara Tambora`

Effect:

Explosive lava fractures.

Uji:

- Visual recognition.
- Damage contribution.
- Target count.
- Trigger frequency.
- Synergy.
- Performance.
- Distinction from pre-evolution weapon.

Evolution harus terasa sebagai perubahan kemampuan senjata, bukan hanya perubahan visual.

## GPR-06.9 — Armor and Artifact Value

Armor baseline:

- Head: +12% Critical Chance.
- Chest: +25 HP.
- Thigh: -15% Dash Lockout.
- Legs: +12% Movement Speed.

Uji apakah setiap slot memberikan manfaat yang relevan.

Jangan mengubah armor ownership menjadi random in-run replacement.

Artifact baseline:

**Gendang Beleq**
- 14 s cooldown.
- 5.5 m radius.
- 45 damage.
- 2.5 s ordinary enemy stop.
- 90 Elite/Boss Poise damage.

**Perisai Sasak**
- 18 s cooldown.
- 35 Shield HP.
- 4 s duration.

Uji activation opportunities, timing, interruption, cooldown, dan perbedaan value.

## GPR-06.10 — Build Expression Test

Lakukan minimal dua full run dengan build yang secara nyata berbeda.

Catat:

- Weapon.
- Jampi.
- Stamps.
- Artifacts.
- Evolution.
- Damage dealt.
- Damage per enemy type.
- Poise contribution.
- Encounter completion time.
- Defensive success.
- Player survival.

Dua build dinyatakan berbeda apabila menghasilkan perilaku combat yang dapat diamati, bukan hanya UI statistics yang berbeda.

### GPR-06 Quality Gate

- [ ] Semua catalog telah diaudit.
- [ ] Jampi mempunyai efek yang jelas.
- [ ] Stamp mempunyai dampak nyata.
- [ ] Anomaly berfungsi sesuai aturan.
- [ ] Disorder terbaca dan konsisten.
- [ ] Draft offers relevan.
- [ ] Reroll dan Eliminate memiliki fungsi.
- [ ] Guaranteed Evolution berjalan.
- [ ] Evolution mengubah pengalaman combat.
- [ ] Minimal dua build memiliki perbedaan perilaku.
- [ ] Build Diversity Report tersedia.

---

# PHASE GPR-07 — RUN PACING & WORLD DESIGN REFINEMENT

**Objective:** Membuat satu run Level 1 terasa menarik dari awal sampai boss, dengan variasi ruang, ancaman, keputusan, dan reward.

## GPR-07.1 — Full Run Structure Audit

Baseline:

- Level 1.
- Tiga zona.
- 8–10 chunk instances.
- Target 12–18 menit.

Struktur:

**Zone I — Arrival**

- 2–3 chunks.
- Pengenalan enemy.
- Early XP.
- Early Dinar.
- Combat learning.

**Zone II — Escalation**

- 3–4 chunks.
- Increased enemy pressure.
- Greed Bell.
- Single-Branch Fork.
- Vendor atau encounter khusus.

**Zone III — Climax**

- 2 regular chunks.
- Relic Altar.
- Boss Approach.
- Boss Arena.

Audit apakah implementasi runtime benar-benar mengikuti struktur tersebut.

## GPR-07.2 — Run Timeline Measurement

Catat waktu aktual.

| Event | Start Time | End Time | Duration |
|---|---|---|---|
| Run Start | | | |
| Zone I | | | |
| Zone II | | | |
| Vendor | | | |
| Greed Bell | | | |
| Zone III | | | |
| Relic Altar | | | |
| Boss Approach | | | |
| Boss Fight | | | |
| Victory | | | |

Tujuannya bukan memaksa semua pemain memiliki durasi identik.

Tujuannya mengetahui bagian mana yang terlalu lama atau terlalu cepat.

Perhatikan pula waktu yang dihabiskan pada menu Draft dan interaksi.

## GPR-07.3 — Encounter Pacing

Buat urutan tekanan:

- Introduction encounter.
- Basic combat.
- Mixed archetype.
- Recovery.
- High-pressure encounter.
- Optional event.
- Reward.
- Elite.
- Boss preparation.
- Boss.

Hindari terlalu banyak encounter intens secara berurutan.

Pemain perlu diberi ruang untuk mengamati lingkungan, mengambil keputusan build, dan mengelola sumber daya.

## GPR-07.4 — Chunk Design Review

Periksa delapan kategori chunk:

1. Open Courtyard.
2. Narrow Ruins.
3. Broken Bridge.
4. Pillar Forest.
5. River Crossing.
6. Treasure Clearing.
7. Hazard Arena.
8. Boss Approach.

Untuk tiap chunk, periksa:

- Visual identity.
- Navigation.
- Encounter capacity.
- Spawn points.
- Loot points.
- Socket connection.
- Camera clearance.
- Obstacle bounds.
- Spawn exclusion zones.
- NavMesh continuity.
- Player escape routes.

Setiap chunk harus mempunyai kontribusi terhadap pengalaman.

Variasi visual tanpa variasi ruang dan gameplay belum cukup.

## GPR-07.5 — Procedural Generation Quality

Audit:

- SeedHierarchy.
- ChunkMapGenerator.
- ChunkStreamingController.
- CuratedChunkSequencer.
- ChunkMetadataSO.

Uji:

- Identical seed.
- Different seed.
- Anti-repetition.
- Fork selection.
- Zone transition.
- Boss approach.
- Invalid sockets.
- NavMesh connectivity.
- Special chunk placement.
- Fallback sequencing.

Pastikan perubahan pada loot RNG tidak mengubah hasil chunk generation.

Pastikan curated fallback tetap siap digunakan.

## GPR-07.6 — Fork Decision Value

Single-Branch Fork bukan sekadar persimpangan visual.

Kedua pilihan seharusnya memberikan alasan untuk dipilih.

Audit apakah setiap branch mempunyai perbedaan melalui data yang tersedia:

- Encounter tag.
- Encounter difficulty.
- Reward.
- Environment.
- Risk.
- Recovery opportunity.

Jangan menambah reward baru tanpa persetujuan desain.

Namun, pilihan branch harus memiliki dampak yang dapat dikenali pemain.

## GPR-07.7 — XP Progression Pacing

Bible formula:

`XP_next = 50 + (CurrentLevel × 25)`

Baseline milestones:

| Milestone | Cumulative XP | Expected Level |
|---|---:|---|
| End Zone I | 280 | Level 3 |
| End Zone II | 980 | Level 7 |
| Boss Entry | 1,560 | Level 9 |

Catatan:

1,560 XP belum mencapai Level 10. Level 10 membutuhkan 1,575 cumulative XP.

Uji apakah jumlah XP dari enemy, gem, dan reward sesuai dengan budget.

Pastikan:

- Boss XP tidak masuk ke pre-boss guarantee.
- XP gem overflow tidak kehilangan nilai.
- Gem merge mempertahankan integer XP.
- XP gem cap 150 tetap dipatuhi.
- Overflow mulai ditangani ketika active count mencapai 120.

Lakukan playtest dengan pemain yang membunuh musuh lebih sedikit dan lebih banyak dari rata-rata.

## GPR-07.8 — Dinar Economy Pacing

Baseline:

| Zone | Expected Dinar |
|---|---:|
| Zone I | 30–35 |
| Zone II | 80–105 |
| Zone III | 65–75 |

Vendor:

- Stamp 60.
- Healing 30.
- Combined 90.

Jangan mengasumsikan semua pemain mampu membeli keduanya.

Bible memang menetapkan keputusan pembelian sebagai pilihan ketika Dinar tidak mencukupi.

Uji:

- Pemain membeli Stamp.
- Pemain membeli Healing.
- Pemain menabung.
- Pemain mengikuti Greed Bell.
- Pemain tidak mengikuti Greed Bell.
- Player memiliki sisa Dinar berbeda ketika memasuki Zone III.

Pastikan ekonomi tidak memaksa pemain mengambil event opsional.

## GPR-07.9 — Greed Bell Risk–Reward

Baseline:

- 30 detik.
- 2× spawn pressure.
- Enemy cap 50.
- 120 XP.
- 25 Dinar.

Uji:

- Pemain dengan HP penuh.
- Pemain dengan HP rendah.
- Pemain dengan build kuat.
- Pemain dengan build lemah.
- Encounter sedang berlangsung.
- Event gagal.
- Event sukses.

Pertanyaan utama:

Apakah Greed Bell benar-benar membuat pemain mempertimbangkan risiko?

Apakah reward terasa sepadan dengan ancaman tambahan?

Apakah event dapat diselesaikan tanpa melanggar spawn budget?

## GPR-07.10 — Full Run Economy Simulation

Lakukan beberapa full run dengan perilaku yang berbeda.

**Run A — Normal**

Mengikuti jalur utama dan menyelesaikan encounter.

**Run B — Optional Event**

Mengambil Greed Bell.

**Run C — Defensive**

Lebih banyak menghindari damage dan membeli Healing.

**Run D — Aggressive**

Lebih banyak combat dan mengejar reward.

**Run E — Failed Run**

Mati sebelum boss.

Bandingkan:

- XP.
- Dinar.
- Weapon Level.
- Jampi.
- Stamps.
- Evolution eligibility.
- Player HP.
- Run duration.
- Reward.

### GPR-07 Quality Gate

- [ ] Run dapat diselesaikan.
- [ ] Durasi berada pada target 12–18 menit atau deviasi mempunyai alasan.
- [ ] Setiap zona memiliki identitas.
- [ ] Encounter pacing tidak monoton.
- [ ] Chunk generation valid.
- [ ] Fork memberikan keputusan.
- [ ] XP sesuai budget.
- [ ] Dinar sesuai budget.
- [ ] Greed Bell memberikan risiko dan reward yang masuk akal.
- [ ] Evolution opportunity tidak rusak oleh RNG.
- [ ] Curated fallback dapat digunakan.
- [ ] Run Pacing Report tersedia.

---

# PHASE GPR-08 — PRESENTATION, UX, AUDIO & NARRATIVE POLISH

**Objective:** Menyatukan seluruh gameplay, visual, animasi, suara, dan cerita menjadi pengalaman yang konsisten dan mempunyai identitas.

## GPR-08.1 — Visual Identity Audit

Tentukan visual identity yang konsisten.

Baseline:

- Dark Fantasy.
- Stylized 3D.
- Nusantara-inspired.
- Corruption through asphalt, rust, and industrial decay.
- Wisha Karat.

Periksa:

- Player silhouette.
- Enemy silhouettes.
- Boss silhouette.
- Environment materials.
- Weapon appearance.
- Lighting.
- Color palette.
- Environment contrast.
- VFX readability.

Pastikan setiap enemy dapat dikenali dari jarak kamera permainan.

## GPR-08.2 — Material and Color Consistency

Gunakan warna yang mempunyai fungsi gameplay.

Baseline material conventions dari implementasi:

- Red: Enemy / Hazard.
- Yellow: Loot / Item.
- Blue: Interactable.
- Player placeholder: Green.

Warna ini merupakan alat pengembangan dan tidak harus menjadi final art direction.

Lakukan visual pass untuk memastikan placeholder tidak dianggap sebagai final assets.

## GPR-08.3 — Player Animation Polish

Audit:

- Idle.
- Walk.
- Backward.
- Strafe.
- Light Attack.
- Heavy Finisher.
- Dash.
- Parry.
- Dodge Counter.
- Parry Counter.
- Cinematic Counter.
- Artifact.
- Hit Reaction.
- Death.

Pastikan:

- Tidak ada animator snapping.
- Tidak ada transition yang mendadak.
- Tidak ada gameplay yang bergantung pada Animation Events.
- Root Motion tidak mengambil authority PlayerMotor.
- Animasi tidak bertentangan dengan action timeline.

## GPR-08.4 — Enemy Animation Polish

Setiap archetype memerlukan:

- Idle.
- Movement.
- Attack anticipation.
- Attack execution.
- Recovery.
- Hit reaction.
- Stagger.
- Death.

Rust Bear dan Wanara memerlukan perhatian lebih karena memiliki peran Elite/Boss.

Jangan mengorbankan attack readability demi animasi yang terlalu kompleks.

## GPR-08.5 — Boss Presentation

Patih Wanara perlu memiliki:

- Memorable introduction.
- Distinctive idle.
- Distinctive movement.
- Heavy attack anticipation.
- Phase transition.
- Cinematic parry reaction.
- Attack recovery.
- Defeat presentation.

## GPR-08.6 — VFX Polish

Audit:

- Melee slash.
- Projectile trails.
- Impact sparks.
- HP hit flash.
- Poise hit flash.
- Critical hit.
- Guard break.
- Bara DoT.
- Petir chain.
- Belerang mark.
- Tirta Suci.
- Disorder explosion.
- Ground Slam ring.
- Boss telegraphs.
- Cinematic resonance ring.
- Healing.
- Shield.
- Loot collection.

Setiap VFX harus mempunyai tujuan.

Hindari efek yang terus-menerus menutupi karakter atau arena.

## GPR-08.7 — Audio Polish

Audio layers:

1. Whoosh.
2. Material Impact.
3. Combat Accent.
4. Defensive Feedback.
5. Telegraph Audio.

Periksa:

- Volume balance.
- Audio priority.
- Voice stealing.
- Impact concurrency.
- Cinematic ducking.
- Telegraph clarity.
- Environmental ambience.
- Boss music.
- Menu audio.
- Interactable audio.

Pastikan telegraph audio masih dapat dibedakan ketika banyak musuh menyerang.

## GPR-08.8 — Camera Refinement

Baseline:

- Orthographic.
- Size 8.5.
- Pitch 45°.
- Yaw 45°.
- Look-ahead 1.0 m.
- Aspect testing 16:9, 16:10, 21:9.
- Camera Occlusion SphereCast 0.6 m.
- Occlusion fade target 35%.

Uji:

- Banyak musuh.
- Boss.
- Arena sempit.
- Kamera dekat obstacle.
- Perpindahan arah cepat.
- Cinematic zoom.
- Camera trauma.
- Aspect ratio berbeda.

Jangan sampai telegraph penting terpotong dari layar.

## GPR-08.9 — HUD Refinement

Informasi prioritas tinggi:

- Player HP.
- Immediate threat.
- Defensive action availability.

Informasi menengah:

- Artifact cooldown.
- Boss state.
- XP progression.

Informasi rendah:

- Build statistics.
- Secondary progression.
- Inventory details.

Uji HUD pada:

- Combat normal.
- Horde.
- Elite combat.
- Boss combat.
- Draft.
- Vendor.
- Pause.
- Victory.
- Game Over.

Pastikan HUD tidak menutupi arena.

## GPR-08.10 — Controls and Accessibility

Uji:

- Keyboard and Mouse.
- Xbox controller.
- PlayStation controller.

Pastikan prompt label benar.

Options:

- Camera Shake.
- Hit Flash.
- Reduced Flash.
- Telegraph shapes.
- Subtitles.
- SFX.
- Music.
- Dialogue volume.

Pastikan setiap opsi benar-benar memberikan perubahan saat diaktifkan.

## GPR-08.11 — Onboarding and Player Learning

Rancang pengalaman pengenalan mekanik menggunakan urutan yang sudah tersedia.

Pemain harus dapat memahami:

1. Cara bergerak.
2. Cara menyerang.
3. Cara mengarahkan serangan.
4. Cara Dash.
5. Perbedaan serangan Parryable dan Unparryable.
6. Cara Perfect Parry.
7. Cara Perfect Dodge.
8. Cara menggunakan Counter.
9. Cara mengumpulkan XP.
10. Cara mengambil upgrade.

Informasi harus diberikan saat relevan.

Jangan menampilkan tutorial panjang yang menghalangi pemain mencoba mekanik.

Gunakan visual cue, prompt, dan konteks encounter.

## GPR-08.12 — Narrative Refinement

Audit:

- Baiq Rumi Kinasih.
- Tirta Kamandalu.
- Wisha Karat.
- Patih Wanara.
- Memory Fragments.
- Partner character.
- Five narrative acts.
- Loom progression.

Memory Fragment structure:

| Act | Fragments | Theme |
|---|---|---|
| I | 1–3 | Encounter |
| II | 4–6 | Promise |
| III | 7–10 | Conflict |
| IV | 11–14 | Curse |
| V | 15–17 | Time Cycle |

Untuk setiap fragment, kembangkan:

- Narrative purpose.
- Character involved.
- Event.
- Emotional context.
- Information revealed.
- Relationship to main story.
- Connection to previous fragment.
- Connection to future fragment.

Jangan membuat seluruh 17 fragment hanya berupa lore exposition.

Sebagian harus mengubah cara pemain memahami peristiwa atau karakter.

Jelaskan secara konsisten hubungan antara identitas Sasak, wilayah Sumbawa, dan interpretasi Nusantara yang digunakan dalam dunia fiksi.

Hindari mengklaim detail budaya atau tradisi nyata tanpa riset dan pemeriksaan yang layak.

## GPR-08.13 — Hub and Meta Progression Presentation

Audit:

- Hub navigation.
- Equipment screen.
- Armor slots.
- Weapon unlocks.
- Loom interface.
- Benang Takdir.
- Memory Fragments.
- Save feedback.
- Dialogue history.

Hub harus berfungsi sebagai tempat persiapan run, bukan menu yang membuat pemain tersesat.

### GPR-08 Quality Gate

- [ ] Visual language konsisten.
- [ ] Placeholder tidak mendominasi final presentation.
- [ ] Player animation sinkron.
- [ ] Enemy animation terbaca.
- [ ] Boss mempunyai presentation identity.
- [ ] VFX tidak mengganggu telegraph.
- [ ] Audio priority benar.
- [ ] Camera tidak menghalangi gameplay.
- [ ] HUD jelas.
- [ ] Keyboard dan gamepad dapat digunakan.
- [ ] Accessibility berfungsi.
- [ ] Mekanik utama dapat dipahami pemain baru.
- [ ] Narrative structure koheren.
- [ ] Hub progression mudah digunakan.

---

# PHASE GPR-09 — FINAL QUALITY ASSURANCE & RELEASE READINESS

**Objective:** Memastikan seluruh sistem dapat bekerja bersama dalam build final tanpa critical bug, progression blocker, atau gameplay failure.

## GPR-09.1 — Full Quality Gate Re-run

Jalankan kembali seluruh Quality Gate Bible:

- 45.1 Combat Response.
- 45.2 Parry and Unparryable Validation.
- 45.3 Dodge Validation.
- 45.4 Crowd Fairness.
- 45.5 Boss Readability.
- 45.6 Damage Queue and Shield.
- 45.7 Pool Safety.
- 45.8 Procedural Reproducibility.
- 45.9 Progression Balance.
- 45.10 Build Expression.
- 45.11 Performance.

Jangan hanya melihat hasil automated tests.

Lampirkan bukti dari runtime.

## GPR-09.2 — Regression Testing

Setelah perubahan besar, jalankan pengujian sistem yang terkait.

Contoh:

Perubahan `PlayerMotor` harus diuji terhadap:

- Dash.
- Perfect Dodge.
- Attack lunge.
- Collision.
- Player facing.

Perubahan `DamageResolver` harus diuji terhadap:

- HP damage.
- Poise damage.
- Shield.
- Anomaly.
- Boss phase gate.
- Environmental damage.

Perubahan `AttackComboSO` harus diuji terhadap:

- Keris.
- Kujang apabila termasuk build target.
- Counter combos.
- Action cancellation.
- Hitbox timeline.
- Animation synchronization.

Tidak boleh ada perubahan tuning yang diam-diam merusak sistem lain.

## GPR-09.3 — Long Session Testing

Lakukan minimal satu sesi run panjang.

Periksa:

- Memory usage.
- Pool reuse.
- Stale references.
- Attack token leaks.
- Animator state.
- Audio source leaks.
- Object accumulation.
- Save system.
- Scene transitions.

## GPR-09.4 — Performance Validation

Bible menetapkan stress configuration:

- Resolution: 1920×1080.
- Duration: 60 seconds.
- Enemies: 50.
- Projectiles: 100.
- XP Gems: 150.

Target:

| Metric | Target |
|---|---|
| Average FPS | 60 |
| 1% Low | At least 55 |
| Gameplay Hot-Path GC.Alloc | 0 B/frame target |
| Recurring allocation after prewarm | None |

Testing harus mencakup dua profil:

- GTX 1050 Ti.
- Intel Iris Xe.

Gunakan Development Build untuk allocation profiling.

Gunakan Release Build untuk FPS validation.

Catat konfigurasi hardware dan graphics settings aktual.

## GPR-09.5 — Final UX Testing

Lakukan satu full run dengan keyboard dan mouse.

Lakukan satu full run dengan gamepad.

Evaluasi:

- Menu.
- Controls.
- HUD.
- Input prompts.
- Draft.
- Vendor.
- Pause.
- Boss.
- Victory.
- Return to Hub.

## GPR-09.6 — Save and Persistence Testing

Uji:

- New game.
- Save.
- Load.
- Death.
- Victory.
- Weapon unlock.
- Armor unlock.
- Memory Fragment unlock.
- Loom progression.
- Save backup.
- Corrupted save recovery.
- Version migration.

Pastikan run-only progression tidak ikut tersimpan sebagai permanent progression.

## GPR-09.7 — Release Build Validation

Buat clean Release Build.

Pastikan:

- Build dapat dijalankan di luar Unity Editor.
- Tidak ada missing assets.
- Tidak ada missing references.
- Tidak ada fatal exceptions.
- Scene loading bekerja.
- Semua scene masuk Build Settings.
- UI responsive.
- Save folder dapat digunakan.
- Audio bekerja.
- Controls bekerja.
- Victory dan Game Over flow bekerja.

## GPR-09.8 — Final Bug Triage

Gunakan kategori:

**P0 — Critical**

- Game tidak bisa dimulai.
- Player tidak bisa dikendalikan.
- Run tidak dapat diselesaikan.
- Boss tidak dapat dikalahkan.
- Save rusak.
- Critical progression blocker.

**P1 — High**

- Damage salah.
- Combat exploit.
- Enemy AI rusak.
- Boss pattern tidak adil.
- Input sering gagal.
- Softlock.

**P2 — Medium**

- Animation glitch.
- Visual feedback tidak konsisten.
- UI issue yang memiliki workaround.
- Audio issue.

**P3 — Low**

- Minor visual defect.
- Minor text issue.
- Non-blocking polish.

Sebelum demo:

- Semua P0 harus selesai.
- P1 harus selesai atau mempunyai workaround yang teruji.
- P2 diprioritaskan berdasarkan dampak.
- P3 boleh masuk backlog jika tidak mengganggu presentasi.

## GPR-09.9 — Final Release Candidate

Buat:

`TLS_ReleaseCandidate_1.0.0`

Simpan:

- Build.
- Build configuration.
- Test report.
- Quality Gate report.
- Performance report.
- Known limitations.
- Credits.
- Asset licenses.
- Final project backup.

Jangan mengubah Release Candidate tanpa membuat build baru dan menjalankan regression testing terkait.

### GPR-09 Quality Gate

- [ ] Semua critical gates pass.
- [ ] Full run dapat diselesaikan.
- [ ] Save/load aman.
- [ ] No critical regression.
- [ ] Performance report tersedia.
- [ ] Keyboard/mouse pass.
- [ ] Gamepad pass.
- [ ] Release build berjalan di luar Editor.
- [ ] P0 bugs = 0.
- [ ] P1 bugs = 0 atau mempunyai workaround yang teruji.
- [ ] Release Candidate tersimpan.
- [ ] Final QA report tersedia.

---

# 2. AI AGENT DEVELOPMENT GOVERNANCE

Bagian ini merupakan aturan kerja wajib bagi Cursor AI Agent dan AI coding agent lainnya.

Tujuan utamanya adalah mencegah agent:

- Membuat duplicate authority.
- Mengubah sistem tanpa memahami konteks.
- Merusak prefab atau scene.
- Menambahkan fitur yang tidak diperlukan.
- Membuat kode tanpa menguji runtime.
- Menganggap compile success sebagai gameplay success.
- Mengubah banyak sistem dalam satu operasi.

## 2.1 Agent Roles

Gunakan lima role.

### ROLE A — Lead Gameplay Designer Agent

Tanggung jawab:

- Membaca Bible.
- Menganalisis mekanik.
- Mengidentifikasi kelemahan desain.
- Membuat tuning proposals.
- Menentukan skenario pengujian.
- Mengevaluasi hasil playtest.
- Menjaga gameplay identity.

Agent ini tidak boleh langsung mengubah seluruh sistem gameplay.

Tugas utamanya adalah menghasilkan design decision yang jelas.

### ROLE B — Unity Gameplay Engineer Agent

Tanggung jawab:

- Mengimplementasikan perubahan C#.
- Memodifikasi ScriptableObjects.
- Memperbaiki bug gameplay.
- Menghubungkan system events.
- Memperbaiki state transition.
- Menjaga ownership architecture.
- Membuat unit dan integration tests.

Agent ini wajib membaca:

- `OWNERSHIP_MAP.md`
- `.cursorrules`
- Master Design Bible
- Relevant task documentation

### ROLE C — Balance Analyst Agent

Tanggung jawab:

- Mengumpulkan angka gameplay.
- Membandingkan baseline dan actual runtime.
- Menghitung damage.
- Mengukur Poise.
- Menganalisis XP.
- Menganalisis Dinar.
- Mengevaluasi Draft Weight.
- Membuat balance report.

Agent ini tidak boleh mengubah angka secara langsung tanpa persetujuan.

### ROLE D — QA & Validation Agent

Tanggung jawab:

- Membuat test scenarios.
- Menjalankan automated tests yang tersedia.
- Memeriksa regressions.
- Memeriksa logs.
- Menilai hasil Quality Gates.
- Menyusun bug reports.

Agent ini harus membedakan:

- Test executed.
- Test passed.
- Test failed.
- Test not run.
- Test blocked.

Jangan mengarang hasil Unity runtime testing yang tidak benar-benar dilakukan.

### ROLE E — Presentation & Narrative Agent

Tanggung jawab:

- Animation review.
- VFX consistency.
- Audio specification.
- HUD review.
- Accessibility.
- Narrative structure.
- Environmental storytelling.
- Art direction consistency.

Agent ini tidak boleh mengubah damage atau combat timing tanpa koordinasi dengan Gameplay Designer.

## 2.2 Agent Task Lifecycle

Setiap task wajib mengikuti proses berikut.

```text
READ SOURCE DOCUMENTS
        |
        v
INSPECT EXISTING CODE
        |
        v
IDENTIFY OWNER AND DEPENDENCIES
        |
        v
PROPOSE CHANGE
        |
        v
WAIT FOR DESIGN APPROVAL
        |
        v
IMPLEMENT SMALL CHANGE
        |
        v
COMPILE AND TEST
        |
        v
INSPECT UNITY REFERENCES
        |
        v
PLAYTEST
        |
        v
REPORT RESULTS
        |
        v
QUALITY GATE REVIEW
        |
        v
MARK AS PASSED
```

## 2.3 Mandatory Preflight

Sebelum agent mengubah file apa pun, agent harus membaca:

1. `Re-make.md`
2. `REMAKE_TRACKER.md`
3. `OWNERSHIP_MAP.md`
4. `AUDIT_FOR_AI.txt`
5. Relevant phase/task document
6. Relevant ScriptableObjects
7. Existing scene/prefab references

Agent harus mengetahui authority yang memiliki sistem tersebut.

## 2.4 One Task, One Scope

Jangan memberikan instruksi:

"Polish semua gameplay."

Tugas tersebut terlalu luas dan berpotensi menyebabkan perubahan tidak terkendali.

Berikan instruksi seperti:

"Audit dan refinement PlayerMotor acceleration serta deceleration. Jangan mengubah ParryDodgeController, DamageResolver, atau WeaponDefinitionSO. Buat tuning proposal terlebih dahulu. Setelah disetujui, lakukan perubahan terbatas dan laporkan hasil test."

Satu task harus memiliki:

- Tujuan.
- Scope.
- Target files.
- Non-goals.
- Dependencies.
- Acceptance criteria.
- Test requirements.
- Expected deliverables.

## 2.5 Parallel Agent Rules

Agent boleh berjalan paralel apabila file ownership tidak bertabrakan.

Contoh:

| Agent A | Agent B | Boleh Paralel? |
|---|---|---|
| Enemy AI analysis | Narrative analysis | Yes |
| Weapon balance analysis | Audio review | Yes |
| PlayerMotor changes | DamageResolver changes | Conditional |
| Same PlayerCombatController | Same PlayerCombatController | No |
| Same WeaponDefinitionSO assets | Same WeaponDefinitionSO assets | No |
| Scene modification | Same scene modification | No |

Jangan membiarkan dua agent menulis file yang sama secara bersamaan.

## 2.6 Mandatory Agent Completion Report

Setiap agent wajib memberikan:

```text
TASK ID:
PHASE:

1. OBJECTIVE
2. DOCUMENTS READ
3. FILES INSPECTED
4. FILES CREATED
5. FILES MODIFIED
6. ARCHITECTURE IMPACT
7. DESIGN DECISIONS
8. TUNING CHANGES
9. TESTS EXECUTED
10. TEST RESULTS
11. UNITY INSPECTOR CHANGES
12. SCENE/PREFAB CHANGES
13. KNOWN LIMITATIONS
14. REGRESSION RISKS
15. QUALITY GATE STATUS
16. RECOMMENDED NEXT TASK
```

Status Quality Gate harus berupa:

- PASSED.
- FAILED.
- NOT VERIFIED.
- BLOCKED.

Tidak boleh menyatakan PASSED hanya berdasarkan compile success.

---

# 3. STANDARD CURSOR AI AGENT PROMPTS

Gunakan prompt berikut sebagai template operasional.

## PROMPT A — Gameplay Audit Agent

```text
You are the Gameplay Audit Agent for
The Last Sasak: Unknown Land.

Before analyzing anything, read:

1. Re-make.md
2. REMAKE_TRACKER.md
3. OWNERSHIP_MAP.md
4. AUDIT_FOR_AI.txt
5. The relevant GPR phase document

Your task is to audit the requested gameplay feature.

STRICT RULES:

- Do not modify project files.
- Do not create new scripts.
- Do not create duplicate authorities.
- Do not assume implementation is correct because it compiles.
- Do not suggest unrelated features.
- Preserve the Master Design Bible.
- Identify actual code behavior, not assumed behavior.

Inspect relevant scripts, ScriptableObjects,
prefabs, scenes, and references.

Produce:

1. Current implementation.
2. Intended Bible behavior.
3. Difference between current and intended behavior.
4. Gameplay weaknesses.
5. Technical weaknesses.
6. Tuning opportunities.
7. Possible regressions.
8. Recommended changes.
9. Required playtests.
10. Acceptance criteria.

Clearly distinguish verified findings
from hypotheses that still require runtime testing.

Do not implement anything.
```

## PROMPT B — Gameplay Design Refinement Agent

```text
You are the Gameplay Design Refinement Agent.

Your task is to refine the design of the specified
The Last Sasak gameplay feature.

Read the Master Design Bible and all relevant
GPR documentation first.

Analyze the feature from:

- Player experience.
- Responsiveness.
- Readability.
- Difficulty.
- Fairness.
- Gameplay depth.
- Interaction with other systems.
- Replay value.

Do not expand the game's scope unnecessarily.

Do not invent replacement systems.

Preserve [LOCK] requirements.

You may propose changes to [TUNING] values,
but every proposed change must include:

1. Existing baseline.
2. Proposed value or direction.
3. Reason.
4. Expected gameplay impact.
5. Possible negative impact.
6. Test scenario.
7. Pass criteria.
8. Rollback condition.

Do not edit project files.
Return a design proposal for review.
```

## PROMPT C — Unity Implementation Agent

```text
You are the Unity Gameplay Implementation Agent.

Implement only the approved GPR task.

Before editing:

1. Read Re-make.md.
2. Read REMAKE_TRACKER.md.
3. Read OWNERSHIP_MAP.md.
4. Read the task specification.
5. Inspect all relevant existing scripts.
6. Inspect ScriptableObject and prefab references.
7. Identify the sole authority for each responsibility.

STRICT RULES:

- Prefer extending existing scripts.
- Preserve existing GUIDs.
- Preserve serialized compatibility.
- Do not create parallel MonoBehaviour authorities.
- Do not recreate scene-owned Player, Camera, HUD,
  Floor, or Core Managers at runtime.
- Do not hand-create ScriptableObject databases.
- Use existing Editor MenuItems where applicable.
- Do not modify unrelated files.
- Do not weaken existing Quality Gates.
- Do not remove error handling just to compile.

After implementation:

1. Compile.
2. Run relevant automated tests.
3. Inspect modified references.
4. Inspect potential state-transition regressions.
5. Report all modified files.
6. Report tests actually executed.
7. Report tests not executed.
8. Report manual Unity steps still required.

Never claim a runtime feature passed
when it has not been tested in Unity.
```

## PROMPT D — Balance Analyst Agent

```text
You are the Balance Analyst for
The Last Sasak: Unknown Land.

Analyze actual gameplay data and existing balance assets.

Do not change values automatically.

Evaluate:

- HP damage.
- Poise damage.
- Actual DPS.
- Theoretical DPS.
- Critical probability.
- Attack frequency.
- Hit rate.
- Enemy time-to-kill.
- Player time-to-die.
- XP income.
- Dinar income.
- Build performance.
- Boss fight duration.

For each recommendation include:

1. Existing baseline.
2. Measured result.
3. Expected result.
4. Difference.
5. Root cause.
6. Proposed adjustment.
7. Expected tradeoff.
8. Validation scenarios.

Do not balance from theoretical DPS alone.

Do not assume a high damage build is automatically
better than a build with better survivability or utility.

Return a detailed report.
Do not edit assets.
```

## PROMPT E — Regression QA Agent

```text
You are the QA and Regression Agent.

Inspect the approved task and identify every system
that could be affected by its changes.

Run available tests.

Verify:

- Compilation.
- State transitions.
- Scene references.
- Prefab references.
- Damage ownership.
- Pool lifecycle.
- Action timing.
- Input behavior.
- Save behavior when relevant.
- Related Quality Gates.

Do not fabricate test results.

For each test report:

TEST:
EXPECTED:
ACTUAL:
STATUS:
EVIDENCE:
REPRODUCTION STEPS:

Classify findings as:

P0 Critical
P1 High
P2 Medium
P3 Low

A feature can only be marked PASSED when all
relevant required validation has been performed.
```

## PROMPT F — Final Design Critic Agent

```text
You are the independent Game Design Critic.

Your task is to challenge the current implementation
of the requested The Last Sasak gameplay feature.

Do not automatically praise the implementation.

Identify:

- Repetitive interactions.
- Weak player decisions.
- Unclear feedback.
- Unfair attacks.
- Dominant strategies.
- Meaningless upgrades.
- Excessive downtime.
- Weak encounter pacing.
- Confusing systems.
- Unnecessary complexity.

Evaluate from the perspective of:

1. New player.
2. Average player.
3. Skilled player.

Differentiate:
- Verified problems.
- Probable problems.
- Unverified hypotheses.

Do not invent new major systems.

Recommend only changes that improve
the current design identity.

Provide a ranked improvement list.
```

---

# 4. GAMEPLAY TUNING MANAGEMENT

## 4.1 Tuning Source of Truth

Seluruh tuning harus dicatat dalam:

`GAMEPLAY_TUNING_LOG.md`

Jangan menyimpan perubahan nilai hanya dalam percakapan AI.

## 4.2 Tuning Record Template

Setiap perubahan harus menggunakan format:

```text
TUNING ID:
PHASE:
SYSTEM:

Original Value:
New Value:

Bible Reference:
ScriptableObject:
Runtime Consumer:

Reason:
Observed Problem:
Expected Improvement:

Test Scenario:
Before Result:
After Result:

Side Effects:
Regression Risk:
Rollback Condition:

Approved By:
Validation Status:
```

## 4.3 One Variable at a Time

Jangan mengubah sekaligus:

- Player speed.
- Enemy speed.
- Attack duration.
- Dash distance.
- Parry duration.
- Damage.

Apabila seluruh nilai berubah bersamaan, kita tidak tahu perubahan mana yang memberikan hasil positif atau negatif.

Gunakan A/B testing secara sederhana:

- Baseline A.
- Tuned B.
- Kondisi pengujian sama.
- Catat hasil.
- Bandingkan.
- Putuskan.

## 4.4 Parameter Classification

Pertahankan klasifikasi Bible.

**[LOCK]**

Tidak boleh berubah tanpa revisi desain.

Contoh:

- One playable protagonist.
- No body-contact damage.
- Centralized DamageResolver.
- One Parry activation processes one attack.
- Perfect Dodge requires genuine threat validation.
- Boss threshold gate.
- Centralized spawn budget.
- Deterministic seed behavior.

**[TUNING]**

Boleh berubah setelah pengujian.

Contoh:

- Movement speed.
- Attack timing.
- Hitstop.
- Camera trauma.
- Enemy damage.
- Boss pattern timing.
- XP distribution.
- Dinar budget.
- Camera values.

**[DEFERRED]**

Tidak dikerjakan sampai milestone yang sesuai.

Contoh:

- Major additional gameplay systems.
- Additional weapon categories.
- Additional enemy archetypes.
- Larger campaign expansion.

---

# 5. FINAL PLAYTEST PROGRAM

## 5.1 Internal Playtest Profiles

Setiap mekanik harus diuji melalui tiga tipe pemain.

### Profile A — Beginner

Karakteristik:

- Belum mengenal gameplay.
- Sering salah melakukan Parry.
- Sering terlambat melakukan Dash.
- Kurang memahami enemy patterns.
- Belum mengerti build synergies.

Tujuan:

Memeriksa apakah game dapat dipahami oleh pemain baru.

### Profile B — Average

Karakteristik:

- Mengerti kontrol.
- Dapat melakukan basic combat.
- Kadang-kadang berhasil Perfect Parry.
- Menggunakan build secara moderat.

Tujuan:

Memeriksa pengalaman gameplay normal.

### Profile C — Skilled

Karakteristik:

- Mengerti seluruh mekanik.
- Konsisten melakukan defense.
- Menggunakan build secara optimal.
- Memaksimalkan damage uptime.

Tujuan:

Memeriksa apakah gameplay tetap memiliki kedalaman ketika dimainkan dengan baik.

## 5.2 Playtest Report

```text
PLAYTEST ID:
BUILD VERSION:
TESTER PROFILE:
RUN SEED:
WEAPON:
BUILD:

RUN DURATION:
ZONE I DURATION:
ZONE II DURATION:
ZONE III DURATION:
BOSS DURATION:

TOTAL DAMAGE DEALT:
TOTAL DAMAGE RECEIVED:
TOTAL ENEMIES KILLED:
TOTAL XP:
TOTAL DINAR:

PERFECT PARRIES:
NORMAL GUARDS:
FAILED PARRIES:

PERFECT DODGES:
FAILED DODGES:

WEAPON LEVEL:
JAMPI:
STAMPS:
EVOLUTION:

PLAYER HP AT BOSS ENTRY:
PLAYER HP AFTER BOSS:

GAMEPLAY PROBLEMS:
CONFUSING MOMENTS:
REPETITIVE MOMENTS:
UNFAIR MOMENTS:
SATISFYING MOMENTS:

BUGS:
RECOMMENDATIONS:
OVERALL EXPERIENCE:
```

## 5.3 Player Feedback Questions

Setelah bermain, tanyakan:

1. Apakah kontrol terasa nyaman?
2. Apakah serangan terasa memuaskan?
3. Apakah kamu memahami jenis serangan musuh?
4. Apakah Parry dan Dodge terasa adil?
5. Apakah ada mekanik yang membingungkan?
6. Apakah pilihan upgrade terasa penting?
7. Apakah ada senjata yang terasa jauh lebih kuat?
8. Apakah encounter terasa berulang?
9. Apakah Boss menyenangkan untuk dilawan?
10. Apakah kamu ingin memainkan run berikutnya?

Jangan hanya mengumpulkan apakah pemain menyukai game.

Minta pemain menjelaskan bagian mana yang membuat mereka merasa demikian.

---

# 6. COMPRESSED PRODUCTION SCHEDULE — DEMO 10 JANUARI 2027

Target demo pada Bible adalah 10 Januari 2027.

Per 3 Desember 2026, jadwal yang tersedia sangat terbatas.

Jadwal berikut adalah jalur prioritas demo, bukan jaminan seluruh refinement akan selesai sempurna dalam 38 hari kalender.

| Period | Focus | Phase |
|---|---|---|
| 3–5 Dec | Audit dan baseline | GPR-00 |
| 6–7 Dec | Instrumentation | GPR-01 |
| 8–13 Dec | Player combat feel | GPR-02 |
| 14–16 Dec | Weapon balance | GPR-03 |
| 17–21 Dec | Enemy AI dan encounter | GPR-04 |
| 22–24 Dec | Boss refinement | GPR-05 |
| 25–28 Dec | Build dan progression | GPR-06 |
| 29 Dec–2 Jan | Run pacing dan world | GPR-07 |
| 3–7 Jan | Presentation dan UX | GPR-08 |
| 8–9 Jan | Final QA dan build | GPR-09 |
| 10 Jan | Demo Day | Release |

Catatan produksi:

- Kerjakan critical defects terlebih dahulu.
- Jangan memulai fitur P2 baru.
- Gunakan asset dan systems yang sudah tersedia.
- Parallelize pekerjaan yang tidak memiliki konflik file.
- Sisihkan waktu untuk runtime testing.
- Apabila satu phase gagal, potong scope non-essential daripada melewati validasi.
- Jangan melakukan perubahan besar pada hari terakhir tanpa regression testing.

Pekerjaan polish yang belum selesai harus diteruskan ke post-demo backlog, bukan dipaksakan masuk ke demo.

---

# 7. POST-DEMO CONTINUATION

Setelah demo, seluruh temuan yang belum selesai masuk ke backlog.

Prioritas selanjutnya:

1. Perbaikan berdasarkan feedback demo.
2. Perluasan variasi encounter.
3. Peningkatan kualitas build.
4. Penambahan kualitas narrative.
5. Additional visual and audio polish.
6. Refinement Hub dan Loom.
7. Perluasan campaign apabila memang dibutuhkan.
8. Additional performance optimization.

Jangan otomatis menambahkan fitur baru hanya karena demo telah selesai.

Gunakan feedback pemain dan hasil telemetry sebagai dasar keputusan.

---

# 8. DEFINITION OF EXCELLENCE

The Last Sasak tidak dinilai bagus hanya karena memiliki banyak sistem.

Game dianggap mencapai kualitas yang ditargetkan apabila memenuhi kondisi berikut.

## 8.1 Combat Excellence

- Movement terasa responsif.
- Serangan memiliki bobot.
- Combo memiliki identitas.
- Parry memberikan kepuasan.
- Dodge terasa adil.
- Counter memiliki payoff.
- Damage feedback jelas.
- Player selalu memahami apa yang terjadi.

## 8.2 Enemy Excellence

- Musuh mempunyai perilaku yang berbeda.
- Archetype memiliki tujuan.
- Crowd menghasilkan tekanan.
- Attack coordination terasa natural.
- Tidak ada unavoidable body contact.
- Enemy movement tidak terlihat kaku.

## 8.3 Weapon Excellence

- Keris unggul pada precision.
- Kujang unggul pada crowd control.
- Tidak ada senjata yang dominan dalam semua situasi.
- Upgrade memberikan dampak nyata.
- Evolution terasa signifikan.

## 8.4 Build Excellence

- Pilihan upgrade relevan.
- Jampi mempunyai identitas.
- Stamps memberikan modifikasi yang terasa.
- Anomaly menghasilkan interaksi.
- Evolution menjadi payoff progression.
- Build yang berbeda menghasilkan perilaku berbeda.

## 8.5 Boss Excellence

- Boss mudah dikenali.
- Setiap serangan dapat dipelajari.
- Telegraph jelas.
- Defense mempunyai timing yang adil.
- Punish window bermakna.
- Phase transition terasa penting.
- Boss fight meninggalkan kesan.

## 8.6 Run Excellence

- Setiap zona memiliki identitas.
- Encounter mempunyai variasi.
- XP progression konsisten.
- Dinar mempunyai keputusan ekonomi.
- Greed Bell terasa opsional.
- Evolution dapat dicapai secara adil.
- Run memiliki pacing.
- Boss menjadi klimaks yang memuaskan.

## 8.7 Presentation Excellence

- Visual identity konsisten.
- Animation sinkron.
- VFX mudah dibaca.
- Audio mempunyai hierarchy.
- Camera mendukung gameplay.
- HUD informatif.
- Accessibility berfungsi.
- Narrative memberikan konteks emosional.

## 8.8 Technical Excellence

- Tidak ada duplicate authority.
- Tidak ada critical runtime exceptions.
- Pool reset aman.
- Save persistence aman.
- Deterministic generation konsisten.
- Spawn budgets dihormati.
- Performance memenuhi target yang disepakati.

---

# 9. FINAL PROJECT EXECUTION RULES

1. Remake Tracker tetap menjadi bukti implementasi baseline.
2. GPR menjadi roadmap refinement.
3. Master Design Bible tetap menjadi authority desain.
4. OWNERSHIP_MAP tetap menjadi authority arsitektur.
5. AI Agent tidak boleh mengubah desain [LOCK] secara informal.
6. AI Agent harus melakukan audit sebelum implementasi.
7. Setiap perubahan harus memiliki alasan.
8. Setiap tuning harus tercatat.
9. Setiap mekanik harus mempunyai test scenario.
10. Automated tests tidak menggantikan playtesting manusia.
11. Tidak boleh mengklaim fitur PASSED tanpa bukti.
12. Tidak boleh membuat duplicate system authority.
13. Tidak boleh merusak serialized compatibility secara sembarangan.
14. Tidak boleh melakukan destructive scene rebuild tanpa izin.
15. Tidak boleh menambahkan major gameplay systems sebelum P1 Quality Gates lulus.
16. Prioritaskan gameplay feel sebelum dekorasi.
17. Prioritaskan encounter quality sebelum menambahkan enemy archetypes.
18. Prioritaskan build expression sebelum menambahkan progression layers.
19. Prioritaskan player understanding sebelum menambahkan kompleksitas.
20. Setiap phase harus ditutup dengan dokumentasi, test results, dan review.

---

# 10. FINAL DEVELOPMENT DIRECTION

**The Last Sasak: Unknown Land — Gameplay Refinement Stage**

Remake Stage telah menyediakan fondasi teknis dan gameplay systems.

Tahap ini akan mengubah fondasi tersebut menjadi pengalaman bermain yang lebih solid.

Target akhirnya bukan sekadar:

- Player bisa menyerang.
- Enemy bisa menyerang.
- Boss bisa dikalahkan.
- Upgrade bisa dipilih.
- Run bisa diselesaikan.

Target akhirnya adalah:

- Player menikmati setiap gerakan.
- Setiap serangan terasa mempunyai bobot.
- Setiap musuh memaksa pemain berpikir.
- Setiap pertarungan memiliki ritme.
- Setiap upgrade mempunyai alasan untuk dipilih.
- Setiap build menghasilkan gaya bermain tersendiri.
- Setiap zona memberikan pengalaman berbeda.
- Setiap keputusan memiliki konsekuensi.
- Setiap pertarungan Boss terasa seperti pencapaian.
- Setiap elemen visual dan audio membantu pengalaman bermain.
- Seluruh sistem bekerja secara konsisten tanpa merusak satu sama lain.

**Development Principle:**

> Do not build more systems just to make the game bigger. Refine existing systems until every mechanic has a clear purpose, every decision has value, and every encounter feels intentional.

**Kasantara Studio — The Last Sasak: Unknown Land**

**Document Status: PROPOSED POST-REMAKE DEVELOPMENT ROADMAP v1.0**