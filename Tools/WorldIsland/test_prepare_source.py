import tempfile
import json
from pathlib import Path
import unittest

import numpy as np
from PIL import Image

from prepare_source import archive_source, pad_samples, read_grayscale, sha256


class SourceRasterTests(unittest.TestCase):
    def test_padding_preserves_every_original_sample_and_direction(self):
        original = np.arange(25, dtype=np.uint16).reshape(5, 5) * 2500
        result = pad_samples(original, 2)
        np.testing.assert_array_equal(result[2:7, 2:7], original)
        self.assertEqual(int(result[0, 0]), 0)
        self.assertEqual(int(result[-1, -1]), 60000)

    def test_neighbours_share_identical_samples(self):
        original = np.arange(25, dtype=np.uint16).reshape(5, 5)
        result = pad_samples(original, 2)
        np.testing.assert_array_equal(result[:5, :5][:, -1], result[:5, 4:][:, 0])
        np.testing.assert_array_equal(result[:5, :5][-1], result[4:, :5][0])

    def test_16_bit_png_round_trip_does_not_reduce_to_8_bits_or_flip(self):
        values = np.array([[0, 1, 256], [32767, 32768, 65534], [65535, 819, 43210]], dtype=np.uint16)
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / "height.png"
            Image.fromarray(values).save(path)
            np.testing.assert_array_equal(read_grayscale(path, 16, 3), values)

    def test_8_bit_input_cannot_masquerade_as_height(self):
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / "height.png"
            Image.fromarray(np.zeros((3, 3), dtype=np.uint8)).save(path)
            with self.assertRaises(ValueError):
                read_grayscale(path, 16, 3)

    def test_archiving_is_byte_exact_and_idempotent(self):
        with tempfile.TemporaryDirectory() as directory:
            source, target = Path(directory) / "source", Path(directory) / "archive"
            source.mkdir()
            (source / "terrain.json").write_text(json.dumps({"files": {}}))
            (source / "payload.bin").write_bytes(bytes(range(256)))
            records = {name: sha256(source / name) for name in ["terrain.json", "payload.bin"]}
            archive_source(source, target, records)
            before = (target / "payload.bin").stat().st_mtime_ns
            archive_source(source, target, records)
            self.assertEqual((target / "payload.bin").read_bytes(), bytes(range(256)))
            self.assertEqual((target / "payload.bin").stat().st_mtime_ns, before)

    def test_archiving_never_overwrites_an_edited_source_copy(self):
        with tempfile.TemporaryDirectory() as directory:
            source, target = Path(directory) / "source", Path(directory) / "archive"
            source.mkdir()
            (source / "terrain.json").write_text(json.dumps({"files": {}}))
            (source / "payload.bin").write_bytes(b"original")
            records = {name: sha256(source / name) for name in ["terrain.json", "payload.bin"]}
            archive_source(source, target, records)
            (target / "payload.bin").write_bytes(b"authored edit")
            with self.assertRaises(ValueError):
                archive_source(source, target, records)
            self.assertEqual((target / "payload.bin").read_bytes(), b"authored edit")


if __name__ == "__main__":
    unittest.main()
