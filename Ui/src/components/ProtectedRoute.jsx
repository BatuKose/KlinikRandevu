import { Navigate, useLocation } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import { rolAnaSayfasi } from '../utils/jwt';

export default function ProtectedRoute({ rol, children }) {
  const { isAuthenticated, user } = useAuth();
  const location = useLocation();

  if (!isAuthenticated) {
    return <Navigate to="/login" replace state={{ from: location }} />;
  }

  if (rol && user?.rol !== rol) {
    return <Navigate to={rolAnaSayfasi(user?.rol)} replace />;
  }

  return children;
}
