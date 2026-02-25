import { useState, useEffect, useCallback, useRef } from 'react';
import ControlPanel from './components/ControlPanel';
import DataTable    from './components/DataTable';
import Toast        from './components/Toast';
import { api }      from './api/apiClient';

const PAGE_SIZE = 50;

const INITIAL_TABLE   = { data: [], total: 0, page: 1, pageSize: PAGE_SIZE, totalPages: 0 };
const INITIAL_LOADING = { import: false, train: false, predict: false, table: false, xlExport: false };

export default function App() {
  const [tableState, setTableState] = useState(INITIAL_TABLE);
  const [filters,    setFilters]    = useState({ namHoc: '', monHoc: '' });
  const [modelInfo,  setModelInfo]  = useState(null);
  const [loading,    setLoading]    = useState(INITIAL_LOADING);
  const [toast,      setToast]      = useState({ visible: false, message: '', type: 'success' });

  const filtersRef = useRef(filters);
  filtersRef.current = filters;

  const toastTimer = useRef(null);
  const showToast = useCallback((message, type = 'success') => {
    if (toastTimer.current) clearTimeout(toastTimer.current);
    setToast({ visible: true, message, type });
    toastTimer.current = setTimeout(
      () => setToast(t => ({ ...t, visible: false })),
      4500
    );
  }, []);

  const fetchTable = useCallback(async (page = 1, overrideFilters = null) => {
    const f = overrideFilters ?? filtersRef.current;
    setLoading(l => ({ ...l, table: true }));
    try {
      const result = await api.getHocSinh({ page, pageSize: PAGE_SIZE, ...f });
      setTableState(prev => ({ ...prev, ...result, page }));
    } catch (err) {
      showToast('Lỗi tải dữ liệu: ' + err.message, 'error');
    } finally {
      setLoading(l => ({ ...l, table: false }));
    }
  }, [showToast]);

  const fetchModelInfo = useCallback(async () => {
    try {
      const info = await api.getModelInfo();
      if (info?.rmse !== undefined) setModelInfo(info);
    } catch { /* not fatal on startup */ }
  }, []);

  useEffect(() => {
    fetchTable(1);
    fetchModelInfo();
  }, []); // eslint-disable-line react-hooks/exhaustive-deps

  const handleImport = async () => {
    setLoading(l => ({ ...l, import: true }));
    try {
      const res = await api.import();
      showToast('✅ Import thành công — ' + res.rowsImported?.toLocaleString('vi-VN') + ' dòng đã được nạp.', 'success');
      fetchTable(1);
    } catch (err) {
      showToast('❌ Import thất bại: ' + err.message, 'error');
    } finally {
      setLoading(l => ({ ...l, import: false }));
    }
  };

  const handleTrain = async () => {
    setLoading(l => ({ ...l, train: true }));
    try {
      const res = await api.train();
      showToast('✅ Huấn luyện thành công — RMSE: ' + res.rmse + ', R²: ' + res.rSquared, 'success');
      await fetchModelInfo();
    } catch (err) {
      showToast('❌ Huấn luyện thất bại: ' + err.message, 'error');
    } finally {
      setLoading(l => ({ ...l, train: false }));
    }
  };

  const handlePredict = async () => {
    setLoading(l => ({ ...l, predict: true }));
    try {
      const res = await api.predict();
      showToast('✅ Dự báo hoàn tất — ' + res.rowsPredicted?.toLocaleString('vi-VN') + ' bản ghi đã được dự báo.', 'success');
      const next = { namHoc: '2025', monHoc: '' };
      setFilters(next);
      fetchTable(1, next);
    } catch (err) {
      showToast('❌ Dự báo thất bại: ' + err.message, 'error');
    } finally {
      setLoading(l => ({ ...l, predict: false }));
    }
  };

  const handleExport = async () => {
    setLoading(l => ({ ...l, xlExport: true }));
    try {
      const blob = await api.exportExcel();
      // Create a temporary Object URL and trigger a hidden <a> click to download
      const url = URL.createObjectURL(blob);
      const anchor = document.createElement('a');
      anchor.href = url;
      anchor.download = 'DuBaoDiem_2025.xlsx';
      document.body.appendChild(anchor);
      anchor.click();
      document.body.removeChild(anchor);
      URL.revokeObjectURL(url);
      showToast('✅ Xuất Excel thành công! File đang được tải xuống.', 'success');
    } catch (err) {
      showToast('❌ Xuất Excel thất bại: ' + err.message, 'error');
    } finally {
      setLoading(l => ({ ...l, xlExport: false }));
    }
  };

  const handleFilterChange = (key, value) => {
    const next = { ...filtersRef.current, [key]: value };
    setFilters(next);
    fetchTable(1, next);
  };

  const handlePageChange = (newPage) => fetchTable(newPage);

  return (
    <div className="h-screen flex flex-col bg-gray-100 overflow-hidden">
      <header className="bg-blue-900 text-white px-6 py-4 shadow-lg shrink-0">
        <div className="flex items-baseline gap-4">
          <h1 className="text-xl font-bold tracking-wide">
            🎓 Hệ thống Dự báo Điểm Cuối Năm
          </h1>
          <span className="text-blue-300 text-xs hidden sm:inline">
            ML.NET · FastTree Regression · 180,000 bản ghi · 15,000 học sinh
          </span>
        </div>
      </header>

      <div className="flex flex-1 overflow-hidden">
        <ControlPanel
          loading={loading}
          filters={filters}
          modelInfo={modelInfo}
          onImport={handleImport}
          onTrain={handleTrain}
          onPredict={handlePredict}
          onExport={handleExport}
          onFilterChange={handleFilterChange}
        />
        <main className="flex-1 p-5 overflow-hidden">
          <DataTable
            data={tableState.data}
            total={tableState.total}
            page={tableState.page}
            pageSize={tableState.pageSize}
            totalPages={tableState.totalPages}
            loading={loading.table}
            onPageChange={handlePageChange}
          />
        </main>
      </div>

      <Toast visible={toast.visible} message={toast.message} type={toast.type} />
    </div>
  );
}
