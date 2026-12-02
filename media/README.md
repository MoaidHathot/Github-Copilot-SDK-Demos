# Optional recording lab: find a slide from its captions

The six core labs use fictional issue comments. This separate exercise uses **one real 28-minute conference recording available to everyone without sign-in**. No attendee needs to source or upload a meeting. The full captions and one frame are in the checkout, so even the visual question works offline. If you only need a quick test of meeting action-item extraction, `dotnet $dll brief kit/meeting.json` and `dotnet $dll brief kit/no-promises.json` still accept the original fictional meeting examples.

**Attribution:** Zbigniew Jędrzejewski-Szmek, *Rewriting pyc files for fun and reproducibility*, FOSDEM 2025, 2 February 2025. [Event page, slides and player](https://archive.fosdem.org/2025/schedule/event/fosdem-2025-4072-rewriting-pyc-files-for-fun-and-reproducibility/). The [FOSDEM video archive](https://video.fosdem.org/2025/ud2218a/) identifies the material as [Creative Commons Attribution 2.0 Belgium](https://creativecommons.org/licenses/by/2.0/be/). Keep this attribution with redistributed material.

| Asset | What is supplied |
|---|---|
| [English WebVTT](fosdem-4072.vtt) | All 325 timestamped cues from the [published subtitles](https://video.fosdem.org/2025/ud2218a/fosdem-2025-4072-rewriting-pyc-files-for-fun-and-reproducibility.vtt); line endings normalized. Captions may contain transcription errors. |
| [Frame at 03:18](fosdem-4072-03m18s.jpg) | One frame extracted from the published video, resized to 960 px wide and encoded as JPEG. |
| [Original recording (WebM, ~78 MiB)](https://video.fosdem.org/2025/ud2218a/fosdem-2025-4072-rewriting-pyc-files-for-fun-and-reproducibility.av1.webm) | Optional full-length video. Download once before class if demonstrating a live seek. The large video is not bundled. |

**Exercise (15–25 minutes):** search the VTT for “no network access.” Give the cue's start time. Seek four seconds into it. Which environment variable is *printed on the slide*? First give the text-only agent just that cue; then inspect the local frame with OCR or an image-capable model. Compare both answers to what is actually visible. The cue starts at **03:14**; the frame at **03:18** shows **`$SOURCE_DATE_EPOCH`** on slide **4/16**. Clear speech at the right moment is not always enough to establish a visual fact.

For a local caption-count task, from the course directory after building the agent:

```powershell
node media/prepare.mjs
$env:WORKSHOP_SOURCE_ROOT = (Resolve-Path .workshop/media).Path
$env:AXII_TASK_FILE = (Resolve-Path media/public-window.json).Path
dotnet agent/bin/Debug/net10.0/Agent.dll axii
# {"task_id":"P-fosdem-captions","mentions":1}
Remove-Item Env:AXII_TASK_FILE, Env:WORKSHOP_SOURCE_ROOT
```

For the optional video adapter, save the WebM locally and run `zakira-replay frames talk.webm --at 03:18 --output-format json`. If the link or media tools are unavailable, open the supplied JPEG instead. For YouTube, use an organizer-owned or appropriately licensed clip. For Teams/SharePoint/Stream, only substitute a recording cleared for all attendees **and** the intended model processing; check playback/caption access from an attendee account. Use the FOSDEM assets otherwise. These distributed examples are public practice, never ranked answer material.
