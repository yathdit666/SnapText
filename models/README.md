# OCR Models (PP-OCRv5 Mobile)

This directory contains the offline ONNX inference models and character dictionary used by SnapText via [RapidOcrNet](https://github.com/BobLd/RapidOcrNet).

## Files & Checksums

| File | Role | Size (bytes) | SHA-256 |
|---|---|---:|---|
| `ch_PP-OCRv5_mobile_det.onnx` | Text box detection (DBNet) | 4,819,576 | `4d97c44a20d30a81aad087d6a396b08f786c4635742afc391f6621f5c6ae78ae` |
| `ch_PP-LCNet_x0_25_textline_ori_cls_mobile.onnx` | 0°/180° orientation classifier | 1,018,508 | `54379ae5174d026780215fc748a7f31910dee36818e63d49e17dc598ecc82df7` |
| `ch_PP-OCRv5_rec_mobile_infer.onnx` | Multilingual/Chinese + Latin/numeric text recognizer | 16,631,306 | `5825fc7ebf84ae7a412be049820b4d86d77620f204a041697b0494669b1742c5` |
| `ppocrv5_dict.txt` | Character set dictionary (18,383 entries, extracted from recognizer metadata) | 74,011 | `17665d27ed39f0deb82007859992d626d3105d0ee4578c120b7c72138dc04d05` |

## Upstream Provenance & License

- **Original Models:** [PaddlePaddle/PaddleOCR](https://github.com/PaddlePaddle/PaddleOCR) (PP-OCRv5 mobile series)
- **ONNX Conversion:** [RapidAI/RapidOCR](https://github.com/RapidAI/RapidOCR) (`RapidAI/RapidOCR` on ModelScope)
- **License:** Apache License 2.0 (see [THIRD_PARTY_NOTICES.md](../THIRD_PARTY_NOTICES.md))
