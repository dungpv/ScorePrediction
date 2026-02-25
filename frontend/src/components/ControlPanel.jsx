import Spinner from './Spinner';

const NAM_HOC_OPTIONS = ['', '2022', '2023', '2024', '2025'];
const MON_HOC_OPTIONS = ['', 'Toán', 'Ngoại ngữ', 'Văn'];

function ActionButton({ onClick, disabled, loading, color, icon, label }) {
  const colors = {
    blue:    'bg-blue-600    hover:bg-blue-700    disabled:bg-blue-300',
    green:   'bg-green-600   hover:bg-green-700   disabled:bg-green-300',
    orange:  'bg-orange-500  hover:bg-orange-600  disabled:bg-orange-300',
    emerald: 'bg-emerald-600 hover:bg-emerald-700 disabled:bg-emerald-300',
  };
  return (
    <button
      onClick={onClick}
      disabled={disabled}
      className={`w-full flex items-center justify-center gap-2 ${colors[color]} text-white font-medium py-2.5 px-4 rounded-lg transition-colors`}
    >
      {loading ? <Spinner /> : <span>{icon}</span>}
      {label}
    </button>
  );
}

function InfoRow({ label, value, valueClass = 'text-green-700' }) {
  return (
    <div className="flex items-center justify-between text-sm">
      <span className="text-gray-500">{label}</span>
      <span className={`font-semibold ${valueClass}`}>{value ?? '—'}</span>
    </div>
  );
}

export default function ControlPanel({
  loading,
  filters,
  modelInfo,
  onImport,
  onTrain,
  onPredict,
  onExport,
  onFilterChange,
}) {
  return (
    <aside className="w-64 shrink-0 bg-white border-r border-gray-200 flex flex-col gap-5 p-5 overflow-y-auto shadow-sm">

      {/* ── Action Buttons ─────────────────────────────── */}
      <section>
        <h2 className="text-[10px] font-bold text-gray-400 uppercase tracking-widest mb-3">
          Thao tác
        </h2>
        <div className="flex flex-col gap-2">
          <ActionButton
            onClick={onImport}
            disabled={loading.import || loading.train || loading.predict}
            loading={loading.import}
            color="blue"
            icon="📥"
            label="Import CSV"
          />
          <ActionButton
            onClick={onTrain}
            disabled={loading.import || loading.train || loading.predict}
            loading={loading.train}
            color="green"
            icon="🧠"
            label="Train Model"
          />
          <ActionButton
            onClick={onPredict}
            disabled={loading.import || loading.train || loading.predict || loading.xlExport}
            loading={loading.predict}
            color="orange"
            icon="🔮"
            label="Predict 2025"
          />

          {/* Dashed separator between predict and export */}
          <div className="border-t border-dashed border-gray-200 my-0.5" />

          <ActionButton
            onClick={onExport}
            disabled={loading.import || loading.train || loading.predict || loading.xlExport}
            loading={loading.xlExport}
            color="emerald"
            icon="📊"
            label="Xuất Excel 2025"
          />
        </div>
      </section>

      <div className="border-t border-gray-100" />

      {/* ── Filters ────────────────────────────────────── */}
      <section>
        <h2 className="text-[10px] font-bold text-gray-400 uppercase tracking-widest mb-3">
          Bộ lọc
        </h2>

        <label className="block mb-3">
          <span className="text-xs font-medium text-gray-600 block mb-1">Năm học</span>
          <select
            value={filters.namHoc}
            onChange={e => onFilterChange('namHoc', e.target.value)}
            className="w-full border border-gray-200 rounded-lg px-3 py-2 text-sm bg-gray-50 focus:outline-none focus:ring-2 focus:ring-blue-400 focus:bg-white transition"
          >
            {NAM_HOC_OPTIONS.map(v => (
              <option key={v} value={v}>{v || 'Tất cả năm'}</option>
            ))}
          </select>
        </label>

        <label className="block">
          <span className="text-xs font-medium text-gray-600 block mb-1">Môn học</span>
          <select
            value={filters.monHoc}
            onChange={e => onFilterChange('monHoc', e.target.value)}
            className="w-full border border-gray-200 rounded-lg px-3 py-2 text-sm bg-gray-50 focus:outline-none focus:ring-2 focus:ring-blue-400 focus:bg-white transition"
          >
            {MON_HOC_OPTIONS.map(v => (
              <option key={v} value={v}>{v || 'Tất cả môn'}</option>
            ))}
          </select>
        </label>
      </section>

      <div className="border-t border-gray-100" />

      {/* ── Model Info ─────────────────────────────────── */}
      <section>
        <h2 className="text-[10px] font-bold text-gray-400 uppercase tracking-widest mb-3">
          Thông tin mô hình
        </h2>

        {modelInfo ? (
          <div className="bg-green-50 border border-green-200 rounded-xl p-3 space-y-2">
            <InfoRow label="RMSE"    value={modelInfo.rmse} />
            <InfoRow label="R²"     value={modelInfo.rSquared} />
            <InfoRow
              label="Mẫu HLuận"
              value={modelInfo.trainingSamples?.toLocaleString('vi-VN')}
              valueClass="text-gray-700"
            />
            <div className="border-t border-green-200 pt-2">
              <p className="text-[11px] text-gray-400 leading-snug">
                {modelInfo.trainedAt
                  ? new Date(modelInfo.trainedAt).toLocaleString('vi-VN')
                  : '—'}
              </p>
            </div>
          </div>
        ) : (
          <div className="bg-gray-50 border border-gray-200 rounded-xl p-3 text-center text-xs text-gray-400">
            Chưa huấn luyện mô hình.<br />
            Bấm <strong>Train Model</strong> để bắt đầu.
          </div>
        )}
      </section>

      {/* ── Legend ─────────────────────────────────────── */}
      <div className="border-t border-gray-100" />
      <section>
        <h2 className="text-[10px] font-bold text-gray-400 uppercase tracking-widest mb-2">
          Chú thích
        </h2>
        <div className="space-y-1.5 text-xs text-gray-500">
          <div className="flex items-center gap-2">
            <div className="w-3 h-3 rounded bg-amber-100 border border-amber-300 shrink-0" />
            Dòng năm 2025 (chưa có điểm CN)
          </div>
          <div className="flex items-center gap-2">
            <div className="w-3 h-3 rounded bg-white border border-gray-200 shrink-0" />
            Dữ liệu lịch sử (2022–2024)
          </div>
          <div className="flex items-center gap-2">
            <span className="text-green-700 font-bold text-sm leading-none">7.5</span>
            Điểm dự báo ML.NET
          </div>
        </div>
      </section>
    </aside>
  );
}
