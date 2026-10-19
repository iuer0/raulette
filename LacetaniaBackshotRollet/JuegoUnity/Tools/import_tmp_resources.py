"""Import the TextMesh Pro essential assets shipped with Unity's uGUI package.

Keeps the original Unity GUIDs, which the supplied menu scene references.
"""
from pathlib import Path
import tarfile

project = Path(__file__).resolve().parents[1]
package = next((project / "Library" / "PackageCache").glob("com.unity.ugui@*/Package Resources/TMP Essential Resources.unitypackage"))

with tarfile.open(package) as archive:
    names = {member.name for member in archive.getmembers()}
    for name in names:
        if not name.endswith("/pathname"):
            continue
        folder = name.rsplit("/", 1)[0]
        pathname = archive.extractfile(name).read().decode().strip()
        target = project / pathname
        target.parent.mkdir(parents=True, exist_ok=True)
        for source, destination in (("asset", target), ("asset.meta", Path(str(target) + ".meta"))):
            member_name = folder + "/" + source
            if member_name in names:
                destination.write_bytes(archive.extractfile(member_name).read())

print("Imported TMP Essential Resources into", project / "Assets" / "TextMesh Pro")
