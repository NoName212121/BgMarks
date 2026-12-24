import os
import sys

import UnityPy

DEFAULT_SRC = r"D:\Game\Hearthstone\Hearthstone_Data"

src = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_SRC
out = os.path.join("research", "assets")
os.makedirs(out, exist_ok=True)

if not os.path.isdir(src):
    print(f"Нет папки: {src}")
    print("Укажи путь: python extract.py 'D:\\Game\\Hearthstone\\Hearthstone_Data'")
    sys.exit(1)

count = 0

for root, _, files in os.walk(src):
    for name in files:
        if not name.lower().endswith((".unity3d", ".asset", ".assets")):
            continue
        path = os.path.join(root, name)
        try:
            env = UnityPy.load(path)
        except Exception:
            continue

        for obj in env.objects:
            if obj.type.name != "Texture2D":
                continue
            try:
                data = obj.read()
                img = data.image
            except Exception:
                continue
            if not img:
                continue

            base = data.m_Name or "texture"
            target = os.path.join(out, f"{base}.png")
            i = 1
            while os.path.exists(target):
                target = os.path.join(out, f"{base}_{i}.png")
                i += 1

            img.save(target)
            count += 1

print(f"Готово: {count} текстур в {out}")
