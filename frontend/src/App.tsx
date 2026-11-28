import StaticPreview from './StaticPreview';
import { LiveApp } from './LiveApp';
export default function App() {
  return import.meta.env.VITE_STATIC_DEMO === 'true' ? <StaticPreview /> : <LiveApp />;
}