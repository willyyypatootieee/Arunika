# Audit Scene Arunika

Tanggal audit: 2026-10-20.

## Dipakai permainan

| Scene | Status | Alasan |
|---|---|---|
| `Assets/Scenes/ArunikaMainMenu.unity` | Dipakai | Scene awal dan editor karakter. |
| `Assets/Scenes/PGNew.unity` | Dipakai | Dunia Basecamp dan pendakian. |

`ProjectSettings/EditorBuildSettings.asset` sekarang hanya memasukkan dua scene tersebut. `SampleScene.unity` dikeluarkan dari Build Settings karena tidak pernah dimuat oleh permainan.

## Tidak dipakai oleh build saat ini — **tidak dihapus**

| Scene | Keterangan |
|---|---|
| `Assets/Scenes/Pengunungan_Forest_VR.unity` | Masih dipakai sebagai sumber oleh editor authoring legacy (`HikingWorldBuilder` dan `MountainForestSceneBuilder`). Jangan hapus sebelum kedua tool dipensiunkan atau diarahkan ulang. |
| `Assets/Scenes/SampleScene.unity` | Scene contoh Unity; tidak direferensikan build/runtime. |
| `Assets/Scenes/BasicScene.unity` | Scene contoh; tidak direferensikan build/runtime. |
| `Assets/2.unity` | Tidak direferensikan build/runtime; perlu inspeksi manual sebelum dihapus. |
| `Assets/Pegunungan.unity` | Tidak direferensikan build/runtime; perlu inspeksi manual sebelum dihapus. |
| `Assets/Pengunungan_new.unity` | Tidak direferensikan build/runtime; perlu inspeksi manual sebelum dihapus. |

Audit ini sengaja tidak menghapus file atau mengganti tool authoring lama.
