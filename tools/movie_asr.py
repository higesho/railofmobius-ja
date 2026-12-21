import sys, json
from faster_whisper import WhisperModel
m = WhisperModel(sys.argv[2] if len(sys.argv) > 2 else 'medium', device='cuda', compute_type='float16')
for name in sys.argv[1].split(','):
    p = f'_jp/work/video/{name}.mp4'
    segs, info = m.transcribe(p, word_timestamps=True, vad_filter=False)
    out = []
    print('==', name, info.language, info.language_probability)
    for s in segs:
        print(f'{s.start:7.2f} {s.end:7.2f} {s.text}')
        out.append({'start': s.start, 'end': s.end, 'text': s.text,
                    'words': [[w.start, w.end, w.word] for w in (s.words or [])]})
    json.dump({'lang': info.language, 'segs': out}, open(f'_jp/work/video/{name}_asr.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
