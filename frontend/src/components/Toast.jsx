const COLORS = {
  success: 'bg-green-600',
  error:   'bg-red-600',
  info:    'bg-blue-600',
};

/**
 * Fixed-position toast notification.
 * Fades in/out via CSS transitions driven by the `visible` prop.
 */
export default function Toast({ visible, message, type = 'success' }) {
  return (
    <div
      className={`
        fixed top-5 right-5 z-50 pointer-events-none
        transition-all duration-300 ease-in-out
        ${visible ? 'opacity-100 translate-y-0' : 'opacity-0 -translate-y-3'}
      `}
    >
      <div className={`${COLORS[type] ?? COLORS.info} text-white px-5 py-3 rounded-xl shadow-2xl text-sm max-w-sm leading-snug`}>
        {message}
      </div>
    </div>
  );
}
