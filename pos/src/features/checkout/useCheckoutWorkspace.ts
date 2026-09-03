import { useEffect, useRef, useState, type Dispatch, type SetStateAction } from 'react';
import type {
  PosAppointmentSummary,
  PosCatalogItem,
  PosEmployeeSummary,
  PosSaleDraft,
  PosWorkspace,
} from '../../core/types';
import { errorMessage } from '../../shared/utils/errors';
import { mergeCatalogItems } from '../catalog/catalogUtils';
import { loadAppointmentsForDate } from '../appointments/appointmentApi';
import {
  loadCheckoutEmployees,
  loadCheckoutWorkspace,
} from './checkoutApi';

interface UseCheckoutWorkspaceOptions {
  accessToken: string;
  appointmentLoadFailed: string;
  branchId: number;
  catalogLoadFailed: string;
  draftLines: PosSaleDraft['lines'];
  employeeLoadFailed: string;
  permissionSignature: string;
  reconcileCatalog: (items: PosCatalogItem[]) => void;
  setAppointments: Dispatch<SetStateAction<PosAppointmentSummary[]>>;
  setCatalog: Dispatch<SetStateAction<PosCatalogItem[]>>;
  setCatalogSearchResults: Dispatch<SetStateAction<PosCatalogItem[] | null>>;
  setError: Dispatch<SetStateAction<string | null>>;
  setIsLoadingAppointments: Dispatch<SetStateAction<boolean>>;
}

/** Owns checkout workspace and branch-context loading. */
export function useCheckoutWorkspace(options: UseCheckoutWorkspaceOptions) {
  const workspaceRequestSequenceRef = useRef(0);
  const contextRequestSequenceRef = useRef(0);
  const [workspace, setWorkspace] = useState<PosWorkspace | null>(null);
  const [employees, setEmployees] = useState<PosEmployeeSummary[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [isLoadingEmployees, setIsLoadingEmployees] = useState(false);
  const [contextNotice, setContextNotice] = useState<string | null>(null);

  useEffect(() => {
    const controller = new AbortController();
    void loadWorkspace(controller.signal);
    return () => controller.abort();
  }, [
    options.accessToken,
    options.branchId,
    options.permissionSignature,
  ]);

  async function loadWorkspace(signal?: AbortSignal) {
    const requestSequence = ++workspaceRequestSequenceRef.current;
    const contextRequestSequence = ++contextRequestSequenceRef.current;
    setIsLoading(true);
    options.setError(null);

    try {
      const result = await loadCheckoutWorkspace(options.accessToken, options.branchId, signal);
      if (signal?.aborted || requestSequence !== workspaceRequestSequenceRef.current) return;

      setWorkspace(result.workspace);
      options.setCatalog((current) => mergeCatalogItems(
        result.catalog,
        options.draftLines.length
          ? current.filter((item) => options.draftLines.some(
              (line) => line.id === item.id && line.type === item.type,
            ))
          : [],
      ));
      options.setCatalogSearchResults(null);

      const refreshedCatalog = mergeCatalogItems(result.catalog, options.draftLines);
      options.reconcileCatalog(refreshedCatalog);
      void loadContextOptions(result.workspace, contextRequestSequence, signal);
    } catch (caught: unknown) {
      if (signal?.aborted || requestSequence !== workspaceRequestSequenceRef.current) return;
      setWorkspace(null);
      options.setCatalog([]);
      options.setCatalogSearchResults(null);
      options.setError(errorMessage(caught, options.catalogLoadFailed));
    } finally {
      if (!signal?.aborted && requestSequence === workspaceRequestSequenceRef.current) {
        setIsLoading(false);
      }
    }
  }

  async function loadContextOptions(
    result: PosWorkspace,
    requestSequence: number,
    signal?: AbortSignal,
  ) {
    options.setIsLoadingAppointments(true);
    setIsLoadingEmployees(true);
    setContextNotice(null);

    const [appointmentResult, employeeResult] = await Promise.allSettled([
      loadAppointmentsForDate(
        options.accessToken,
        result.branch.id,
        result.branch.todayLocalDate,
        signal,
      ),
      loadCheckoutEmployees(options.accessToken, result.branch.id, signal),
    ]);

    if (signal?.aborted || requestSequence !== contextRequestSequenceRef.current) return;

    const notices: string[] = [];
    if (appointmentResult.status === 'fulfilled') {
      options.setAppointments(
        [...appointmentResult.value.items].sort(
          (a, b) => a.localStartTime.localeCompare(b.localStartTime),
        ),
      );
    } else {
      options.setAppointments([]);
      notices.push(options.appointmentLoadFailed);
    }

    if (employeeResult.status === 'fulfilled') {
      setEmployees(employeeResult.value.filter((employee) => employee.isActive));
    } else {
      setEmployees([]);
      notices.push(options.employeeLoadFailed);
    }

    setContextNotice(notices.join(' ') || null);
    options.setIsLoadingAppointments(false);
    setIsLoadingEmployees(false);
  }

  function resetWorkspaceContext() {
    contextRequestSequenceRef.current += 1;
    setEmployees([]);
    setContextNotice(null);
  }

  return {
    contextNotice,
    employees,
    isLoading,
    isLoadingEmployees,
    loadWorkspace,
    resetWorkspaceContext,
    setContextNotice,
    setEmployees,
    workspace,
  };
}
