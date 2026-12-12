"""Small format fixtures, not real geography or scientific observations."""
from datetime import date
import gzip
import json
from pathlib import Path
import tempfile
import unittest
import zipfile
import data_bundle as b

class BundleTests(unittest.TestCase):
    def test_roundtrip_and_rejections(self):
        with tempfile.TemporaryDirectory() as root:
            p=Path(root);folder=p/"fixture";folder.mkdir();archive=p/"fixture.zip"
            grids={name:{"rows":1,"cols":1} for name in ("terrain","climate","chemistry","runoff","frost","hydro","satellite")}
            (folder/"grids.json").write_text(json.dumps(grids),encoding="utf8")
            (folder/"boundary.json").write_text("[[[0,0],[0,1],[1,0],[0,0]]]",encoding="utf8")
            (folder/"worldcover2021.bin.gz").write_bytes(gzip.compress(b"\x01"))
            days=(date(2021,1,1)-date(1990,1,1)).days
            sizes={"terrain.bin":12,"climate.bin":288,"chemistry.bin":12,"runoff.bin":4,"moisture.bin":144,"winter.bin":4,"frost.bin":2*days,"incoming.bin":4,"acc.bin":4,"dir.bin":1}
            for name,n in sizes.items():(folder/name).write_bytes(bytes(n))
            (folder/"private.agroparsel").write_text("fixture",encoding="utf8")
            with self.assertRaises(ValueError):b.build(folder,archive,False)
            (folder/"SYNTHETIC").touch()
            with self.assertRaises(ValueError):b.build(folder,archive,True)
            (folder/"SYNTHETIC").unlink()
            b.build(folder,archive,True);b.verify(archive)
            self.assertTrue(archive.with_suffix(".zip.sha256").exists())
            with zipfile.ZipFile(archive) as z:self.assertNotIn("private.agroparsel",z.namelist())
            tampered=p/"tampered.zip"
            with zipfile.ZipFile(archive) as src,zipfile.ZipFile(tampered,"w") as dst:
                for name in src.namelist():dst.writestr(name,b"X"*12 if name=="terrain.bin" else src.read(name))
            with self.assertRaises(ValueError):b.verify(tampered)
            with zipfile.ZipFile(archive,"a") as z:z.writestr("../outside","bad")
            with self.assertRaises(ValueError):b.verify(archive)
            (folder/"terrain.bin").write_bytes(b"bad")
            with self.assertRaises(ValueError):b.build(folder,p/"wrong.zip",True)
if __name__=="__main__":unittest.main()
