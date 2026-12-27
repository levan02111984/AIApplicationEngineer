using RagPipelineDemo.Rag;
using System.Diagnostics;
namespace RagPipelineDemo
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("Hello, World!");
            var ingestion = new IngestionService();  //1 : Load du lieu mau tu cac nguon Wiki, SQL, PDF
            var chunker = new ChunkingService(); // 2. : Cat cac tai lieu thanh cac chunk nho voi kich thuoc va do goi dau tu tuy chinh
            var indexer = new EmbeddingAndIndexService(); // 3 Nhung vector la lap chi muc
            var retriever = new RetrievalService(indexer); // 4 : Truy van & Xep hang lai
            var guardrails = new GuardrailsAndEvalService(); //6 : Rao can , quy tac va danh gia
            var generator = new GenerationService(); // 5 tao cau tra loi



            // --- LUỒNG OFFLINE (DATA INGESTION & INDEXING) ---
            // Nạp dữ liệu thô từ các nguồn
            var dataSources = ingestion.LoadSampleSources(); 

            //cat nho thanh nhung doan luu vao array
            var chunks = chunker.Chunk(dataSources, chunkSize: 100, overlap: 20);
            // Tạo vector và lưu vào chỉ mục
            indexer.Index(chunks); // Lưu các chunk vào cơ sở dữ liệu vector (vector database)  


            Console.WriteLine($"Indexed {chunks.Count} chunks from {dataSources.Count} documents.\n");

            // --- BỘ DỮ LIỆU KIỂM THỬ CHUẨN (GOLDEN TEST SET - STAGE 6) ---
            var evalCases = new[]
            {
                // Test case 1: Hỏi về số ngày nghỉ phép năm, kỳ vọng tìm ra doc-1 trong phòng HR
                (Question: "How many annual leave days and what is the carry-over limit?", ExpectedDocId: "doc-1", DeptFilter: "hr"),
                // Test case 2: Hỏi về sự cố Redis stream lag, kỳ vọng tìm ra doc-2 trong phòng Platform
                (Question: "What should I check when Redis stream lag spikes?", ExpectedDocId: "doc-2", DeptFilter: "platform")
            };

            // Biến cộng dồn điểm Recall@K để tính trung bình toàn bộ bộ test
            double recallSum = 0;

            // --- LUỒNG ONLINE (QUERY -> RETRIEVE -> GENERATE -> EVAL) ---
            foreach (var testCase in evalCases)
            {
                // Bắt đầu bấm giờ đo độ trễ (Latency) cho truy vấn hiện tại
                var sw = Stopwatch.StartNew();

                // Bước 1: Kiểm tra rào chắn an toàn đầu vào (Input Guardrail)
                var (allowed, reason) = guardrails.ValidateInput(testCase.Question);
                // Nếu vi phạm chính sách an toàn thì từ chối và chuyển sang câu tiếp theo
                if (!allowed)
                {
                    Console.WriteLine($"[BLOCKED] {reason}");
                    continue;
                }

                // Bước 2: Tạo bộ lọc metadata theo phòng ban và truy xuất Top-3 chunk tốt nhất
                var filter = new Dictionary<string, string> { ["dept"] = testCase.DeptFilter };
                var retrieved = retriever.Retrieve(testCase.Question, topK: 3, metadataFilter: filter);

                // Bước 3: Tổng hợp ngữ cảnh và sinh câu trả lời
                var result = generator.Generate(testCase.Question, retrieved, sw.Elapsed.TotalMilliseconds);
                // Dừng đồng hồ bấm giờ
                sw.Stop();

                // Bước 4: Hậu kiểm câu trả lời có bám sát nguồn và tính điểm Recall@K
                bool groundedOk = guardrails.ValidateGroundedOutput(result.Answer, retrieved);
                double recallAtK = guardrails.ComputeRecallAtK(retrieved, testCase.ExpectedDocId);
                // Cộng dồn điểm Recall@K
                recallSum += recallAtK;

                // Bước 5: Ghi log giám sát (Observability: câu hỏi, câu trả lời, Recall, độ trễ, token)
                Console.WriteLine($"Q: {result.Question}");
                Console.WriteLine($"A: {result.Answer}");
                Console.WriteLine($"Metrics: Recall@K={recallAtK:0.0} | Grounded={groundedOk} | Latency={result.LatencyMs:0.2f}ms | EstTokens={result.EstimatedTokens}");
                Console.WriteLine(new string('-', 70));
            }

            // In ra điểm Recall@K trung bình của toàn bộ tập đánh giá (dùng làm cổng kiểm soát trong CI/CD)
            Console.WriteLine($"Avg Recall@K: {recallSum / evalCases.Length:0.00}");
        }
    }
}
