const BASE_URL = import.meta.env.VITE_API_URL || 'http://localhost:5050';

const handleResponse = async (res) => {
  const body = await res.json().catch(() => ({ message: `HTTP ${res.status}` }));
  if (!res.ok) throw new Error(body.message || `HTTP ${res.status}`);
  return body;
};

export const api = {
  /** POST /api/data/import */
  import: () =>
    fetch(`${BASE_URL}/api/data/import`, { method: 'POST' }).then(handleResponse),

  /**
   * GET /api/hocsinh
   * @param {{ page?: number, pageSize?: number, namHoc?: string|number, monHoc?: string }} params
   */
  getHocSinh: (params = {}) => {
    const filtered = Object.fromEntries(
      Object.entries(params).filter(([, v]) => v !== '' && v != null)
    );
    const query = new URLSearchParams(filtered).toString();
    return fetch(`${BASE_URL}/api/hocsinh?${query}`).then(handleResponse);
  },

  /** POST /api/ml/train */
  train: () =>
    fetch(`${BASE_URL}/api/ml/train`, { method: 'POST' }).then(handleResponse),

  /** POST /api/ml/predict */
  predict: () =>
    fetch(`${BASE_URL}/api/ml/predict`, { method: 'POST' }).then(handleResponse),

  /** GET /api/ml/model-info */
  getModelInfo: () =>
    fetch(`${BASE_URL}/api/ml/model-info`).then(handleResponse),

  /**
   * GET /api/scores/export-2025
   * Returns a Promise<Blob> containing the .xlsx binary.
   * The caller is responsible for creating an Object URL and triggering download.
   */
  exportExcel: async () => {
    const res = await fetch(`${BASE_URL}/api/scores/export-2025`);
    if (!res.ok) {
      const body = await res.json().catch(() => ({ message: `HTTP ${res.status}` }));
      throw new Error(body.message || `HTTP ${res.status}`);
    }
    return res.blob();
  },
};
