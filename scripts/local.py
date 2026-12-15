import json
from http.server import BaseHTTPRequestHandler, HTTPServer
import numpy as np
import onnxruntime as ort
from tokenizers import Tokenizer

tok = Tokenizer.from_file("weights/tokenizer.json")
tok.no_truncation()
options = ort.SessionOptions()
options.intra_op_num_threads = 4
model = ort.InferenceSession("weights/model.onnx", options, providers=["CPUExecutionProvider"])

def embed(text):
    ids = np.array([tok.encode(text).ids], dtype=np.int64)
    if ids.size > 8192:
        raise ValueError()
    values = model.run(None, dict(input_ids=ids, attention_mask=np.ones_like(ids),
                                  token_type_ids=np.zeros_like(ids)))[0]
    return values.mean(axis=1)[0].tolist()

class Handler(BaseHTTPRequestHandler):
    def do_POST(self):
        try:
            size = int(self.headers["Content-Length"])
            if not 0 < size <= 100000:
                raise ValueError()
            data = json.loads(self.rfile.read(size))
            result = embed(data) if self.path == "/embed" else generate(data)
            blob = json.dumps(result).encode()
            self.send_response(200)
            self.end_headers()
            self.wfile.write(blob)
        except Exception:
            self.send_error(500)

HTTPServer(("127.0.0.1", 18662), Handler).serve_forever()
