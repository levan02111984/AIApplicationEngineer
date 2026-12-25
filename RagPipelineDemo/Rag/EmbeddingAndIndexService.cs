using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace RagPipelineDemo.Rag
{
    public sealed class EmbeddingAndIndexService
    {
        // Số chiều cố định của vector embedding (thực tế thường là 768, 1536 hoặc 3072)
        private const int Dim = 64;
        // Kho lưu trữ vector in-memory (ở production sẽ thay bằng pgvector, Qdrant hoặc Pinecone)
        private readonly List<IndexedChunk> _store = [];

        // Hàm nhận danh sách chunk, chuyển thành vector và nạp vào chỉ mục
        public void Index(IReadOnlyList<DocumentChunk> chunks)
        {
            // Xóa dữ liệu cũ trong kho trước khi nạp mới
            _store.Clear();
            // Duyệt qua từng chunk
            foreach (var chunk in chunks)
            {
                // Tính vector embedding cho nội dung chunk và lưu vào kho
                _store.Add(new IndexedChunk(chunk, Embed(chunk.Content)));
            }
        }

        // Hàm chuyển đổi một đoạn văn bản thành vector số thực có độ dài Dim
        public float[] Embed(string text)
        {
            // Khởi tạo mảng vector toàn giá trị 0
            var vec = new float[Dim];
            // Tách văn bản thành các từ (token) chữ thường, loại bỏ dấu câu
            var tokens = text.ToLowerInvariant()
                .Split([' ', ',', '.', ':', ';', '(', ')', '-', '/'], StringSplitOptions.RemoveEmptyEntries);

            // Duyệt qua từng từ để ánh xạ vào các chiều của vector (Feature Hashing)
            foreach (var token in tokens)
            {
                // Băm từ hiện tại bằng thuật toán SHA-256 để lấy mảng byte cố định
                var hash = SHA256.HashData(Encoding.UTF8.GetBytes(token));
                // Lấy 2 byte đầu chia lấy dư cho Dim để xác định vị trí chiều trong vector
                int bucket = BitConverter.ToUInt16(hash, 0) % Dim;
                // Dùng byte thứ 3 để quyết định cộng (+1) hay trừ (-1) nhằm giảm xung đột băm
                float sign = (hash[2] % 2 == 0) ? 1f : -1f;
                // Cộng dồn trọng số vào chiều tương ứng
                vec[bucket] += sign;
            }

            // Chuẩn hóa vector về độ dài đơn vị (L2 Norm = 1) để tính Cosine Similarity nhanh
            Normalize(vec);
            // Trả về vector hoàn chỉnh
            return vec;
        }

        // Hàm lọc các chunk trong kho dựa trên điều kiện metadata (Metadata Filtering)
        public IEnumerable<IndexedChunk> QueryWithFilter(Dictionary<string, string>? filters = null)
        {
            // Nếu không truyền bộ lọc thì trả về toàn bộ kho dữ liệu
            if (filters is null || filters.Count == 0)
                return _store;

            // Chỉ giữ lại các chunk thỏa mãn tất cả cặp key-value trong bộ lọc
            return _store.Where(item =>
                filters.All(f => item.Chunk.Metadata.TryGetValue(f.Key, out var v) && v == f.Value));
        }

        // Hàm tính độ tương đồng Cosine giữa 2 vector đã chuẩn hóa (chính là tích vô hướng)
        public static double CosineSimilarity(float[] a, float[] b)
        {
            // Biến tích lũy tổng tích từng cặp phần tử
            double dot = 0;
            // Cộng dồn a[i] * b[i] trên toàn bộ số chiều
            for (int i = 0; i < Dim; i++) dot += a[i] * b[i];
            // Trả về điểm tương đồng (từ -1 đến 1)
            return dot;
        }

        // Hàm chuẩn hóa L2 giúp đưa độ dài Euclid của vector về bằng 1
        private static void Normalize(float[] v)
        {
            // Biến tính tổng bình phương các phần tử
            double sumSq = 0;
            // Tính tổng v[i]^2
            for (int i = 0; i < v.Length; i++) sumSq += v[i] * v[i];
            // Nếu là vector 0 thì thoát để tránh chia cho 0
            if (sumSq == 0) return;
            // Tính nghịch đảo căn bậc hai của tổng bình phương
            float inv = (float)(1.0 / Math.Sqrt(sumSq));
            // Nhân từng phần tử với hệ số chuẩn hóa
            for (int i = 0; i < v.Length; i++) v[i] *= inv;
        }
    }
}
