# AI Audit Bundle — Unity

Audit ini dibuat otomatis dari project Unity pada `2026-12-02T12:07:50+07:00`.

## Urutan membaca
1. Baca `00_project_map.md` untuk memahami versi Unity, daftar Scene, jumlah file, dan seluruh path.
2. Baca semua `code_*.md` untuk memahami implementasi C#, shader, dan source code lain.
3. Baca semua `unity_data_*.md` untuk memahami konfigurasi, Scene, Prefab, ScriptableObject, Material, dan data serialisasi Unity.
4. Cocokkan referensi asset berdasarkan GUID yang tercantum pada project map.

## Batasan audit
Audit ini tidak memasukkan isi file binary seperti FBX, PNG, JPG, WAV, MP3, DLL, EXE, dan file model/tekstur lainnya. File tersebut tetap muncul pada daftar path beserta ukuran dan GUID bila tersedia. Folder cache/build dikecualikan. File yang terlihat berpotensi menyimpan credential tidak disalin.

## Instruksi untuk AI
Perlakukan audit ini sebagai gambaran struktur project, bukan izin untuk mengasumsikan perilaku yang tidak terlihat di source. Saat memberi saran perubahan:
- sebutkan path file yang tepat;
- periksa apakah class, method, field, dan reference memang ada pada audit;
- jangan menyarankan membuat ulang sistem yang sudah tersedia;
- jelaskan file mana yang perlu diubah dan dampaknya ke file lain;
- bila informasi tidak tersedia, nyatakan bahwa bagian tersebut belum dapat diverifikasi.

## Ringkasan dump
- Code files embedded: 331; output parts: 131.
- Unity/config text files embedded: 285; output parts: 116.
