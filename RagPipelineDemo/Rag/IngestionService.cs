using System;
using System.Collections.Generic;
using System.Text;

namespace RagPipelineDemo.Rag
{
    public sealed class IngestionService
    {
        // Hàm trả về danh sách các tài liệu mẫu giả lập từ Wiki, SQL và PDF
        public IReadOnlyList<RawDocument> LoadSampleSources()
        {
            // Trả về danh sách bất biến chứa 3 tài liệu mẫu
            return
            [
                // Tài liệu 1: Quy định nghỉ phép từ nguồn Wiki nội bộ
                new RawDocument(
                    "doc-1",                                                                                                                                                                    // ID tài liệu
                    "wiki",                                                                                                                                                                     // Nguồn: Wiki
                    "Leave Policy 2026",                                                                                                                                                        // Tiêu đề
                    "Employees receive 15 annual leave days per year. Carry-over is capped at 5 days until March 31. Sick leave requires a medical certificate after 3 consecutive days.",      // Nội dung chính sách nghỉ phép
                    new() { ["tenant"] = "default", ["dept"] = "hr" }                                                                                                                           // Metadata phục vụ lọc theo tenant và phòng ban HR
                ),
                // Tài liệu 2: Sổ tay xử lý sự cố từ nguồn cơ sở dữ liệu SQL
                new RawDocument(
                    "doc-2",                                                                                                                                                                    // ID tài liệu
                    "sql",                                                                                                                                                                      // Nguồn: SQL
                    "Incident Runbook",                                                                                                                                                         // Tiêu đề
                    "When Redis stream lag exceeds 5000 messages, check consumer group acks first, inspect PostgreSQL lock waits, and scale workers horizontally only after verifying DLQ.",      // Nội dung hướng dẫn vận hành
                    new() { ["tenant"] = "default", ["dept"] = "platform" }                                                                                                                     // Metadata thuộc phòng ban Platform
                ),
                // Tài liệu 3: Quy tắc bảo mật từ file PDF
                new RawDocument(
                    "doc-3",                                                                                                                                                                    // ID tài liệu
                    "pdf",                                                                                                                                                                      // Nguồn: PDF
                    "Security Guardrails",                                                                                                                                                      // Tiêu đề
                    "Never expose API keys, connection strings, or PII in prompts or logs. Always ground answers in retrieved chunks and cite chunk IDs.",                                      // Nội dung quy tắc an toàn
                    new() { ["tenant"] = "default", ["dept"] = "security" }                                                                                                                     // Metadata thuộc phòng ban Security
                )
            ];
        }
    }
}
