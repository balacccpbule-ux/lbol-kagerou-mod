"""Stacking notes are part of the two card faces only, never the status description."""
from pathlib import Path
import re

# Group by permanent effects, not by whether playing the card a second time
# performs a one-off action. R24 and R25 have different persistent/instant parts.
GRADED = set("C17 C18 H10 H31 R11 R13 R14 R16 R17 R21 R22 R30 U22 U25 U26 U29 U42 U43 U45 U49".split())
SINGLE = set("R26 R27 U41 U51 U59".split())
PARTIAL = {"R24":1, "R25":2}
NOTES = {
    "ZhHans": ("不能叠加。", "追加转月不能叠加。", "持续效果不能叠加。"),
    "ZhHant": ("不能疊加。", "追加轉月不能疊加。", "持續效果不能疊加。"),
    "En": ("Doesn't stack.", "The extra Moonshift doesn't stack.", "Ongoing effects don't stack."),
    "Ja": ("重複しない。", "追加の月相移動は重複しない。", "持続効果は重複しない。"),
    "Ko": ("중첩되지 않습니다.", "추가 월상 이동은 중첩되지 않습니다.", "지속 효과는 중첩되지 않습니다."),
    "De": ("Nicht stapelbar.", "Der zusätzliche Mondwechsel ist nicht stapelbar.", "Dauereffekte sind nicht stapelbar."),
    "Es": ("No se acumula.", "El cambio lunar adicional no se acumula.", "Los efectos continuos no se acumulan."),
    "Fr": ("Non cumulable.", "Le changement de phase supplémentaire ne se cumule pas.", "Les effets continus ne se cumulent pas."),
    "Hu": ("Nem halmozódik.", "A további holdfázisváltás nem halmozódik.", "A tartós hatások nem halmozódnak."),
    "It": ("Non cumulabile.", "Il cambio di fase aggiuntivo non si accumula.", "Gli effetti continui non si accumulano."),
    "Pl": ("Nie kumuluje się.", "Dodatkowa zmiana fazy nie kumuluje się.", "Efekty ciągłe nie kumulują się."),
    "Pt": ("Não acumula.", "A mudança lunar extra não acumula.", "Os efeitos contínuos não acumulam."),
    "Ru": ("Не суммируется.", "Дополнительная смена фазы не суммируется.", "Постоянные эффекты не суммируются."),
    "Tr": ("Birikmez.", "Ek ay evresi değişimi birikmez.", "Sürekli etkiler birikmez."),
    "Uk": ("Не накопичується.", "Додаткова зміна фази не накопичується.", "Тривалі ефекти не накопичуються."),
    "Vi": ("Không cộng dồn.", "Lần chuyển pha trăng bổ sung không cộng dồn.", "Hiệu ứng kéo dài không cộng dồn."),
}

def classify(cards):
    hunt = (Path(__file__).resolve().parents[1]/'Source/Mechanics/HuntPowers.Generated.cs').read_text('utf-8-sig')
    unique = set(re.findall(r'class KgAbility(\w+)Def\s*:\s*HuntPowerDef\b', hunt)) | SINGLE
    active = {k for k,c in cards.items() if c['type']=='能力' and not c.get('archived')}
    groups = (unique, GRADED, set(PARTIAL))
    if set.union(*groups) != active or sum(map(len,groups)) != len(active):
        raise ValueError('Review stacking for changed abilities: '+str(active ^ set.union(*groups)))
    return {**dict.fromkeys(unique,0),**PARTIAL}

def verify(table, lang, kinds):
    for key,card in table.items():
        kind=kinds.get(key[2:]) if key.startswith('Kg') else None
        for k in ('Description','UpgradedDescription'):
            lines = card.get(k,'').splitlines()
            notes=[s for s in lines if s in NOTES[lang]]
            wanted=[] if kind is None else [NOTES[lang][kind]]
            if notes != wanted or wanted and lines[-1:] != wanted:
                raise ValueError(f'{lang} {key} {k}: {notes} vs {wanted}')
