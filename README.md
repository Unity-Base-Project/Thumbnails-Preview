# Thumbnails Preview

A high-performance Unity Editor extension to preview Particle System Prefabs directly within the **Project Window**. This package places a tiny play icon `►` over any particle system prefab, drawing a beautifully static preview representation of the burst by default. Upon hovering your mouse over it, a real-time simulated reproduction of your VFX plays immediately!

## Inspiration & Credit
This package was inspired by and developed as a Project Window alternative to the original repository:
**[UnityParticleSystemPreview by akof1314](https://github.com/akof1314/UnityParticleSystemPreview)** (which provides particle previews for the Inspector Window).

## Features
- **Hover Playback:** Previews VFX in the Project Window in real-time only when hovered over, saving your CPU/GPU.
- **Static Thumbnail Caching:** Automatically simulates 0.5s forward on un-hovered prefabs so you can clearly see the effects rather than a blank beginning.
- **Highly Performant:** Uses Unity's built-in `PreviewRenderUtility` cleanly, efficiently discarding utility references upon mouse exit.

## Installation

### Via Git URL (Unity Package Manager)
1. Open **Window → Package Manager**
2. Click **+ → Add package from git URL...**
3. Enter: `https://github.com/Unity-Base-Project/Thumbnails-Preview.git`

### Via manifest.json
Add to your `Packages/manifest.json`:
```json
"com.lamhd.thumbnailspreview": "https://github.com/Unity-Base-Project/Thumbnails-Preview.git"
```
