import Pagination from './Pagination';

const COLUMNS = [
  { key: 'maHocSinh',   label: 'Mã HS',      align: 'left'   },
  { key: 'hoTen',       label: 'Họ tên',      align: 'left'   },
  { key: 'namHoc',      label: 'Năm',         align: 'center' },
  { key: 'monHoc',      label: 'Môn học',     align: 'left'   },
  { key: 'diemHK1',     label: 'Điểm HK1',   align: 'center' },
  { key: 'diemCuoiNam', label: 'Điểm CN',    align: 'center' },
  { key: 'diemDuBao',   label: 'Dự báo 🔮',  align: 'center' },
];

function ScoreBadge({ value, isPredicted = false, isMissing = false }) {
  if (isMissing)
    return <span className="text-gray-300 italic text-xs">—</span>;

  const val = typeof value === 'number' ? value.toFixed(1) : value;

  if (isPredicted)
    return (
      <span className="inline-block bg-green-100 text-green-800 font-bold px-2 py-0.5 rounded-full text-xs">
        {val}
      </span>
    );

  // colour the score: red < 5, yellow 5–6.5, green > 6.5
  const num = parseFloat(val);
  const colour =
    num < 5.0  ? 'text-red-600'    :
    num < 6.5  ? 'text-yellow-600' :
                 'text-gray-800';

  return <span className={`font-medium ${colour}`}>{val}</span>;
}

export default function DataTable({
  data,
  total,
  page,
  pageSize,
  totalPages,
  loading,
  onPageChange,
}) {
  const start = total > 0 ? (page - 1) * pageSize + 1 : 0;
  const end   = Math.min(page * pageSize, total);

  return (
    <div className="bg-white rounded-xl shadow-sm border border-gray-200 flex flex-col overflow-hidden h-full">

      {/* ── Top bar ─────────────────────────────────────── */}
      <div className="flex items-center justify-between px-5 py-3 border-b border-gray-100 shrink-0">
        <span className="text-sm text-gray-500">
          {total > 0
            ? `Hiển thị ${start.toLocaleString('vi-VN')} – ${end.toLocaleString('vi-VN')} / ${total.toLocaleString('vi-VN')} bản ghi`
            : 'Chưa có dữ liệu'}
        </span>
        {loading && (
          <span className="text-xs text-blue-500 animate-pulse font-medium">
            ⏳ Đang tải...
          </span>
        )}
      </div>

      {/* ── Table ───────────────────────────────────────── */}
      <div className="overflow-auto flex-1">
        <table className="w-full text-sm border-collapse">
          <thead className="sticky top-0 z-10">
            <tr className="bg-blue-900 text-white">
              {COLUMNS.map(col => (
                <th
                  key={col.key}
                  className={`px-4 py-3 font-semibold text-${col.align} whitespace-nowrap text-xs tracking-wide uppercase`}
                >
                  {col.label}
                </th>
              ))}
            </tr>
          </thead>

          <tbody>
            {data.length === 0 && !loading ? (
              <tr>
                <td colSpan={7} className="text-center py-16 text-gray-400">
                  <div className="text-4xl mb-3">📭</div>
                  <p className="text-sm">Không có dữ liệu.</p>
                  <p className="text-xs mt-1">Bấm <strong>Import CSV</strong> để nạp dữ liệu vào hệ thống.</p>
                </td>
              </tr>
            ) : (
              data.map((row, idx) => {
                const is2025    = row.namHoc === 2025;
                const hasPred   = row.diemDuBao != null;
                const isEvenRow = idx % 2 === 0;

                const rowClass = is2025
                  ? 'bg-amber-50 hover:bg-amber-100'
                  : isEvenRow
                    ? 'bg-white hover:bg-gray-50'
                    : 'bg-gray-50/60 hover:bg-gray-100';

                return (
                  <tr
                    key={`${row.maHocSinh}-${row.namHoc}-${row.monHoc}`}
                    className={`${rowClass} transition-colors border-b border-gray-100`}
                  >
                    {/* Mã HS */}
                    <td className="px-4 py-2.5 font-mono text-xs text-gray-500 whitespace-nowrap">
                      {row.maHocSinh}
                    </td>

                    {/* Họ tên */}
                    <td className="px-4 py-2.5 text-gray-800 whitespace-nowrap">
                      {row.hoTen}
                    </td>

                    {/* Năm học badge */}
                    <td className="px-4 py-2.5 text-center">
                      <span className={`inline-block px-2 py-0.5 rounded-full text-xs font-semibold ${
                        is2025
                          ? 'bg-amber-200 text-amber-800'
                          : 'bg-gray-200 text-gray-600'
                      }`}>
                        {row.namHoc}
                      </span>
                    </td>

                    {/* Môn học */}
                    <td className="px-4 py-2.5 text-gray-700 whitespace-nowrap">
                      {row.monHoc}
                    </td>

                    {/* Điểm HK1 */}
                    <td className="px-4 py-2.5 text-center">
                      <ScoreBadge value={row.diemHK1} isMissing={row.diemHK1 == null} />
                    </td>

                    {/* Điểm cuối năm — empty for 2025 */}
                    <td className="px-4 py-2.5 text-center">
                      <ScoreBadge
                        value={row.diemCuoiNam}
                        isMissing={row.diemCuoiNam == null}
                      />
                    </td>

                    {/* Dự báo — shown only after predict */}
                    <td className="px-4 py-2.5 text-center">
                      {hasPred
                        ? <ScoreBadge value={row.diemDuBao} isPredicted />
                        : <span className="text-gray-300 text-xs">—</span>
                      }
                    </td>
                  </tr>
                );
              })
            )}
          </tbody>
        </table>
      </div>

      {/* ── Pagination ──────────────────────────────────── */}
      {totalPages > 1 && (
        <div className="border-t border-gray-100 px-5 py-3 shrink-0">
          <Pagination
            page={page}
            totalPages={totalPages}
            onPageChange={onPageChange}
          />
        </div>
      )}
    </div>
  );
}
