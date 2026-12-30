"""Records the announcements of the underground in four languages.

English, Japanese and Chinese: Kokoro-82M (Apache-2.0). Korean: MeloTTS-Korean (MIT).
Usage: python make.py <folder of a MeloTTS checkout> <folder for the files> [ko en ja zh]
Needs: torch kokoro misaki pyopenjtalk-plus jieba pypinyin cn2an ordered-set jamo g2pkk python-mecab-ko anyascii transformers soundfile
"""
import os, re, sys, types
import numpy as np, soundfile as sf, torch

# Newer versions of torch have no compiler for scripts any more; these run as they are.
if not hasattr(torch.jit, "script"): torch.jit.script = lambda f, *a, **k: f

# The stops in the order of MetroLine.Name.
STOPS = [
    ("서율중앙", "Suh-yool Central", "ソユル中央", "瑞律中央"),
    ("새솔공원", "Sae-sohl Park", "セソル公園", "新松公园"),
    ("한빛시장", "Hahn-bit Market", "ハンビッ市場", "韩光市场"),
    ("푸른숲", "Poo-reun Forest", "プルンスプ", "青林"),
    ("별마루", "Byeol-mahroo", "ピョルマル", "星峰"),
    ("한누리대", "Hahn-nooree University", "ハンヌリ大学", "韩世大学"),
    ("서율", "Suh-yool Station", "ソユル", "瑞律"),
    ("시청", "City Hall", "市庁", "市厅"),
    ("청복궁", "Chung-bok-goong", "チョンボックン", "青福宫"),
    ("은행나무", "Ginkgo", "ウネンナム", "银杏"),
    ("서율대입구", "Suh-yool National University", "ソユル大学入口", "瑞律大学"),
    ("인만공항", "In-mahn Airport", "インマン空港", "仁满机场"),
]
# What is added where one changes from one line to the other (Hanbit Market, Hannuri Univ., Seoyul Station).
CHANGE = {
    2: (" 공항철도로 갈아타실 수 있습니다.", " Transfer here for the Airport Railroad.", "空港鉄道は、お乗り換えです。", "可换乘机场铁路。"),
    5: (" 1호선, 2호선, 공항철도로 갈아타실 수 있습니다.", " Transfer here for Line 1, Line 2, and the Airport Railroad.", "1号線、2号線、空港鉄道はお乗り換えです。", "可换乘1号线、2号线和机场铁路。"),
    6: (" 1호선, 2호선, 공항철도로 갈아타실 수 있습니다.", " Transfer here for Line 1, Line 2, and the Airport Railroad.", "1号線、2号線、空港鉄道はお乗り換えです。", "可换乘1号线、2号线和机场铁路。"),
}
LINES = {
    "next": ("다음 역은, {0}, {0}역입니다. 내리실 문은 오른쪽입니다.", "The next stop is {0}. The doors are on your right.",
             "次は、{0}、{0}駅です。お出口は、右側です。", "下一站是，{0}站。请从右侧车门下车。"),
    "this": ("이번 역은, {0}, {0}역입니다. 내리실 문은 오른쪽입니다.", "This stop is {0}. The doors are on your right.",
             "まもなく、{0}、{0}駅です。お出口は、右側です。", "本站是，{0}站。请从右侧车门下车。"),
    "comes": ("지금, {0} 방면으로 가는 열차가 들어오고 있습니다. 한 걸음 물러서 주시기 바랍니다.",
              "The train for {0} is now arriving.",
              "まもなく、{0}方面行きの電車がまいります。", "开往{0}方向的列车即将进站。"),
}
SHUTS = ("출입문을 닫겠습니다.", "The doors are closing.", None, None)
LANGS = ("ko", "en", "ja", "zh")


def korean(checkout):
    import importlib.machinery
    from transformers import AutoModelForMaskedLM, AutoTokenizer  # before the empty modules below
    # The model for the sense of words, in the format that holds numbers only.
    plain = AutoModelForMaskedLM.from_pretrained
    AutoModelForMaskedLM.from_pretrained = lambda name, **k: plain(name, revision="280b7b79f6f9a6eaf02d0d3ccf7874ae6a6bc816", use_safetensors=True, **k)
    for name in ("torchaudio", "librosa", "librosa.util", "librosa.filters"):
        if name not in sys.modules:
            m = types.ModuleType(name); m.__path__ = []; m.__spec__ = importlib.machinery.ModuleSpec(name, None); m.mel = m.pad_center = m.normalize = m.tiny = None; sys.modules[name] = m
    # Only the Korean part of the package, without the other languages it would load.
    import importlib.util
    root = os.path.join(checkout, "melo")
    for name, path in (("melo", root), ("melo.text", os.path.join(root, "text"))):
        spec = importlib.util.spec_from_file_location(name, os.path.join(path, "__init__.py"), submodule_search_locations=[path])
        m = importlib.util.module_from_spec(spec); sys.modules[name] = m
        if name == "melo.text": spec.loader.exec_module(m)
    # The analyser of words under the name that g2pkk looks for on Windows.
    import mecab, importlib.machinery as im
    e = types.ModuleType("eunjeon"); e.Mecab = mecab.MeCab; e.__spec__ = im.ModuleSpec("eunjeon", None); sys.modules["eunjeon"] = e
    sys.modules["melo.monotonic_align"] = types.ModuleType("melo.monotonic_align")  # only for training
    import melo.text.korean as kr
    from melo.models import SynthesizerTrn
    from melo import commons
    from huggingface_hub import hf_hub_download
    import json
    c = json.load(open(hf_hub_download("myshell-ai/MeloTTS-Korean", "config.json"), encoding="utf8"))
    ids = {s: i for i, s in enumerate(c["symbols"])}; d = c["data"]
    net = SynthesizerTrn(len(c["symbols"]), d["filter_length"] // 2 + 1, c["train"]["segment_size"] // d["hop_length"], n_speakers=d["n_speakers"],
                         num_tones=c["num_tones"], num_languages=c["num_languages"], **c["model"]).eval()
    net.load_state_dict(torch.load(hf_hub_download("myshell-ai/MeloTTS-Korean", "checkpoint.pth"), map_location="cpu", weights_only=True)["model"], strict=True)
    from melo.text import cleaned_text_to_sequence

    def say(text):
        norm = kr.text_normalize(text); phones, tones, word2ph = kr.g2p(norm)
        p, t, l = cleaned_text_to_sequence(phones, tones, "KR", ids); p, t, l = (commons.intersperse(x, 0) for x in (p, t, l))
        word2ph = [w * 2 for w in word2ph]; word2ph[0] += 1
        bert = kr.get_bert_feature(norm, word2ph, "cpu"); n = len(p)
        with torch.no_grad():
            torch.manual_seed(7)
            a = net.infer(torch.LongTensor([p]), torch.LongTensor([n]), torch.LongTensor([d["spk2id"]["KR"]]), torch.LongTensor([t]), torch.LongTensor([l]),
                          torch.zeros(1, 1024, n), bert[None], sdp_ratio=.2, noise_scale=.5, noise_scale_w=.6, length_scale=.94)[0][0, 0].numpy()
        return a, d["sampling_rate"]
    return say


def kokoro(code, voice, repo, speed):
    from kokoro import KPipeline
    pipe = KPipeline(lang_code=code, repo_id=repo, device="cpu")

    def say(text):
        torch.manual_seed(7)
        return np.concatenate([np.asarray(r.audio) for r in pipe(text, voice=voice, speed=speed) if r.audio is not None]), 24000
    return say


def tidy(a, rate):
    """Without the silence at either end, all equally loud."""
    a = np.asarray(a, dtype=np.float32); loud = np.where(np.abs(a) > .012)[0]
    a = a[max(0, loud[0] - rate // 40):loud[-1] + rate // 10]; ramp = np.linspace(0, 1, rate // 100, dtype=np.float32); a[:len(ramp)] *= ramp; a[-len(ramp):] *= ramp[::-1]
    return np.clip(a * min(.1 / np.sqrt(np.mean(a[np.abs(a) > .01] ** 2)), .95 / np.max(np.abs(a))), -1, 1)


if __name__ == "__main__":
    checkout, out, langs = sys.argv[1], sys.argv[2], sys.argv[3:] or LANGS
    os.makedirs(out, exist_ok=True)
    make = {"ko": lambda: korean(checkout), "en": lambda: kokoro("a", "af_heart", "hexgrad/Kokoro-82M", .95),
            "ja": lambda: kokoro("j", "jf_alpha", "hexgrad/Kokoro-82M", 1.0), "zh": lambda: kokoro("z", "zf_001", "hexgrad/Kokoro-82M-v1.1-zh", 1.0)}
    # Those that are there already stay as they are.
    first = int(os.environ.get("FIRST_STOP", "0"))
    for lang in langs:
        say, i = make[lang](), LANGS.index(lang)
        jobs = [(f"{kind}-{n}-{lang}", line[i].format(stop[i]) + (CHANGE[n][i] if kind == "next" and n in CHANGE else "")) for kind, line in LINES.items() for n, stop in enumerate(STOPS)]
        if SHUTS[i]: jobs.append((f"shuts-0-{lang}", SHUTS[i]))
        for name, text in jobs:
            if int(name.split("-")[1]) < first: continue
            a, rate = say(text); a = tidy(a, rate); sf.write(os.path.join(out, name + ".ogg"), a, rate, format="OGG", subtype="VORBIS")
            print(name, f"{len(a) / rate:.1f} s", text, flush=True)
