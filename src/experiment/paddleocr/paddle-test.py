# Install dependencies:
# python -m pip install paddlepaddle==3.2.0 -i https://www.paddlepaddle.org.cn/packages/stable/cpu/                                                                                      
#
from time import perf_counter
from paddleocr import PaddleOCR

# Initialize PaddleOCR with CPU (use_gpu=False)
# 'use_angle_cls=True' helps with rotated text
ocr = PaddleOCR(
    text_detection_model_name="PP-OCRv5_mobile_det", # using model optimized for mobile devices
    text_recognition_model_name="PP-OCRv5_mobile_rec",
    lang="vi",
    use_doc_orientation_classify=False, 
    use_doc_unwarping=False, 
    use_textline_orientation=False) # text detection + text recognition


print("   ✓ Khởi tạo thành công")

img_path = '../../../data-sample/123-nqcp.signed_images/page_001.png'
start = perf_counter()

result = ocr.predict(img_path)

end = perf_counter()
duration_ms = (end - start) * 1000

print(f"   ✓ OCR hoàn thành trong {duration_ms:.0f} ms")
# Process and print results
for res in result:
    res.print()
    res.save_to_img("output")
    res.save_to_json("output")
