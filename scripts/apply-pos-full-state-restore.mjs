import { readFile, writeFile } from 'node:fs/promises';

const phaseThreePath = 'pos/src/features/shell/PhaseThreePosShell.tsx';
const phaseFivePath = 'pos/src/features/shell/PhaseFivePosShell.tsx';

function replaceOnce(source, search, replacement, label) {
  if (!source.includes(search)) {
    throw new Error(`POS full-state codemod could not find: ${label}`);
  }
  return source.replace(search, replacement);
}

let phaseThree = await readFile(phaseThreePath, 'utf8');

phaseThree = replaceOnce(
  phaseThree,
  "import { PosSaleProvider, usePosSale } from '../sale/PosSaleProvider';\n",
  "import { PosSaleProvider, usePosSale } from '../sale/PosSaleProvider';\nimport {\n  clearStoredPosUiState,\n  readStoredPosUiState,\n  writeStoredPosUiState,\n  type LineDiscountDraft,\n  type LineOverrideDraft,\n  type PaymentDraft,\n  type SelectedCustomer,\n} from '../sale/posUiState';\n",
  'PhaseThree UI-state import',
);

phaseThree = replaceOnce(
  phaseThree,
  "type SelectedCustomer = Pick<PosCustomerSummary, 'id' | 'code' | 'fullName' | 'mobile'>;\ntype LineDiscountDraft = { calculationMethod: PosDiscountMethod; valueText: string; reason: string };\ntype LineOverrideDraft = { priceText: string; reason: string };\ntype PaymentDraft = {\n  key: string;\n  salonPaymentMethodId: string;\n  amountText: string;\n  cashTenderedText: string;\n  externalReference: string;\n};\n\n",
  '',
  'PhaseThree local UI-state types',
);

phaseThree = replaceOnce(
  phaseThree,
  "  const copy: PhaseThreeCopy = phaseThreeCopy[locale];\n  const searchInputRef = useRef<HTMLInputElement>(null);\n  const {\n",
  "  const copy: PhaseThreeCopy = phaseThreeCopy[locale];\n  const searchInputRef = useRef<HTMLInputElement>(null);\n  const restoredUiStateRef = useRef(readStoredPosUiState(\n    session.user.currentBranchId || session.user.defaultBranchId,\n  ));\n  const didHandleInitialBranchRef = useRef(false);\n  const didHydrateQuoteRef = useRef(false);\n  const {\n",
  'PhaseThree hydration refs',
);

phaseThree = replaceOnce(
  phaseThree,
  "  const [payments, setPayments] = useState<PaymentDraft[]>([]);\n",
  "  const [payments, setPayments] = useState<PaymentDraft[]>(\n    () => restoredUiStateRef.current?.payments ?? [],\n  );\n",
  'PhaseThree payment hydration',
);

phaseThree = replaceOnce(
  phaseThree,
  "  const [selectedCustomer, setSelectedCustomer] = useState<SelectedCustomer | null>(null);\n  const [appointments, setAppointments] = useState<PosAppointmentSummary[]>([]);\n  const [selectedAppointmentId, setSelectedAppointmentId] = useState('');\n  const [employees, setEmployees] = useState<PosEmployeeSummary[]>([]);\n  const [lineEmployeeIds, setLineEmployeeIds] = useState<Record<string, string>>({});\n  const [lineDiscounts, setLineDiscounts] = useState<Record<string, LineDiscountDraft>>({});\n  const [lineOverrides, setLineOverrides] = useState<Record<string, LineOverrideDraft>>({});\n",
  "  const [selectedCustomer, setSelectedCustomer] = useState<SelectedCustomer | null>(\n    () => restoredUiStateRef.current?.selectedCustomer ?? null,\n  );\n  const [appointments, setAppointments] = useState<PosAppointmentSummary[]>([]);\n  const [selectedAppointmentId, setSelectedAppointmentId] = useState(\n    () => restoredUiStateRef.current?.selectedAppointmentId ?? '',\n  );\n  const [employees, setEmployees] = useState<PosEmployeeSummary[]>([]);\n  const [lineEmployeeIds, setLineEmployeeIds] = useState<Record<string, string>>(\n    () => restoredUiStateRef.current?.lineEmployeeIds ?? {},\n  );\n  const [lineDiscounts, setLineDiscounts] = useState<Record<string, LineDiscountDraft>>(\n    () => restoredUiStateRef.current?.lineDiscounts ?? {},\n  );\n  const [lineOverrides, setLineOverrides] = useState<Record<string, LineOverrideDraft>>(\n    () => restoredUiStateRef.current?.lineOverrides ?? {},\n  );\n",
  'PhaseThree context hydration',
);

phaseThree = replaceOnce(
  phaseThree,
  "  useEffect(() => {\n    resetContextState();\n  }, [draft.branchId]);\n\n  useEffect(() => {\n    invalidateQuote();\n  }, [draft, selectedCustomer?.id, selectedAppointmentId, lineEmployeeIds, lineDiscounts, lineOverrides]);\n",
  "  useEffect(() => {\n    if (!didHandleInitialBranchRef.current) {\n      didHandleInitialBranchRef.current = true;\n      return;\n    }\n    const stored = readStoredPosUiState(draft.branchId);\n    if (stored) {\n      setSelectedCustomer(stored.selectedCustomer);\n      setSelectedAppointmentId(stored.selectedAppointmentId);\n      setLineEmployeeIds(stored.lineEmployeeIds);\n      setLineDiscounts(stored.lineDiscounts);\n      setLineOverrides(stored.lineOverrides);\n      setPayments(stored.payments);\n    } else {\n      resetContextState();\n    }\n  }, [draft.branchId]);\n\n  useEffect(() => {\n    if (!didHydrateQuoteRef.current) {\n      didHydrateQuoteRef.current = true;\n      return;\n    }\n    invalidateQuote();\n  }, [draft, selectedCustomer?.id, selectedAppointmentId, lineEmployeeIds, lineDiscounts, lineOverrides]);\n",
  'PhaseThree branch and quote hydration effects',
);

phaseThree = replaceOnce(
  phaseThree,
  "  useEffect(() => {\n    setIsPaymentReviewOpen(false);\n  }, [payments]);\n\n",
  "  useEffect(() => {\n    setIsPaymentReviewOpen(false);\n  }, [payments]);\n\n  useEffect(() => {\n    writeStoredPosUiState({\n      branchId: draft.branchId,\n      selectedCustomer,\n      selectedAppointmentId,\n      lineEmployeeIds,\n      lineDiscounts,\n      lineOverrides,\n      payments,\n    });\n  }, [\n    draft.branchId,\n    selectedCustomer,\n    selectedAppointmentId,\n    lineEmployeeIds,\n    lineDiscounts,\n    lineOverrides,\n    payments,\n  ]);\n\n",
  'PhaseThree persistence effect',
);

phaseThree = replaceOnce(
  phaseThree,
  "      setQuote(result);\n      setPayments(createInitialPayments(result, workspace.paymentMethods));\n",
  "      setQuote(result);\n      const restoredPayments = readStoredPosUiState(draft.branchId)?.payments ?? [];\n      setPayments(restoredPayments.length > 0\n        ? restoredPayments\n        : createInitialPayments(result, workspace.paymentMethods));\n",
  'PhaseThree restored split payments',
);

phaseThree = replaceOnce(
  phaseThree,
  "  function resetContextState() {\n    setSelectedCustomer(null);\n",
  "  function resetContextState() {\n    clearStoredPosUiState(draft.branchId);\n    setSelectedCustomer(null);\n",
  'PhaseThree clear persisted UI state',
);

await writeFile(phaseThreePath, phaseThree);

let phaseFive = await readFile(phaseFivePath, 'utf8');

phaseFive = replaceOnce(
  phaseFive,
  "} from '../sale/PosSaleProvider';\nimport { PhaseFourPosShell } from './PhaseFourPosShell';\n",
  "} from '../sale/PosSaleProvider';\nimport {\n  POS_UI_STATE_CHANGED_EVENT,\n  emptyPosSaleUiState,\n  readStoredPosUiState,\n  writeStoredPosUiState,\n  type PosSaleUiState,\n} from '../sale/posUiState';\nimport { PhaseFourPosShell } from './PhaseFourPosShell';\n",
  'PhaseFive UI-state import',
);

phaseFive = replaceOnce(
  phaseFive,
  "  createdAtUtc: string;\n  draft: PosSaleDraft;\n};\n",
  "  createdAtUtc: string;\n  draft: PosSaleDraft;\n  uiState: PosSaleUiState;\n};\n",
  'HeldBill UI state',
);

phaseFive = replaceOnce(
  phaseFive,
  "    restoreNote: 'Cart, walk-in details, notes and invoice discount are restored. Recheck saved customer, appointment and line options.',\n",
  "    restoreNote: 'Cart, customer, appointment, employees, discounts, price overrides and split-payment rows are restored.',\n",
  'English restore note',
);

phaseFive = replaceOnce(
  phaseFive,
  "    restoreNote: 'تتم استعادة السلة وبيانات العميل العابر والملاحظات وخصم الفاتورة. راجع العميل المحفوظ والموعد وخيارات العناصر.',\n",
  "    restoreNote: 'تتم استعادة السلة والعميل والموعد والموظفين والخصومات وتعديل السعر ودفعات السداد.',\n",
  'Arabic restore note',
);

phaseFive = replaceOnce(
  phaseFive,
  "  const [activeDraft, setActiveDraft] = useState<PosSaleDraft | null>(\n    () => readStoredPosDraft(branchId),\n  );\n",
  "  const [activeDraft, setActiveDraft] = useState<PosSaleDraft | null>(\n    () => readStoredPosDraft(branchId),\n  );\n  const [activeUiState, setActiveUiState] = useState<PosSaleUiState>(\n    () => readStoredPosUiState(branchId) ?? emptyPosSaleUiState(branchId),\n  );\n",
  'PhaseFive active UI state',
);

phaseFive = replaceOnce(
  phaseFive,
  "    setActiveDraft(readStoredPosDraft(branchId));\n    setHeldBills(readHeldBills(heldStorageKey, branchId));\n",
  "    setActiveDraft(readStoredPosDraft(branchId));\n    setActiveUiState(readStoredPosUiState(branchId) ?? emptyPosSaleUiState(branchId));\n    setHeldBills(readHeldBills(heldStorageKey, branchId));\n",
  'PhaseFive branch UI hydration',
);

phaseFive = replaceOnce(
  phaseFive,
  "  useEffect(() => {\n    const handleDraftChanged = (event: Event) => {\n      const next = (event as CustomEvent<PosSaleDraft>).detail;\n      if (next?.branchId === branchId) setActiveDraft(next);\n    };\n    window.addEventListener(POS_DRAFT_CHANGED_EVENT, handleDraftChanged);\n    return () => window.removeEventListener(POS_DRAFT_CHANGED_EVENT, handleDraftChanged);\n  }, [branchId]);\n\n",
  "  useEffect(() => {\n    const handleDraftChanged = (event: Event) => {\n      const next = (event as CustomEvent<PosSaleDraft>).detail;\n      if (next?.branchId === branchId) setActiveDraft(next);\n    };\n    window.addEventListener(POS_DRAFT_CHANGED_EVENT, handleDraftChanged);\n    return () => window.removeEventListener(POS_DRAFT_CHANGED_EVENT, handleDraftChanged);\n  }, [branchId]);\n\n  useEffect(() => {\n    const handleUiStateChanged = (event: Event) => {\n      const next = (event as CustomEvent<PosSaleUiState>).detail;\n      if (next?.branchId === branchId) setActiveUiState(next);\n    };\n    window.addEventListener(POS_UI_STATE_CHANGED_EVENT, handleUiStateChanged);\n    return () => window.removeEventListener(POS_UI_STATE_CHANGED_EVENT, handleUiStateChanged);\n  }, [branchId]);\n\n",
  'PhaseFive UI-state event listener',
);

phaseFive = replaceOnce(
  phaseFive,
  "      createdAtUtc: new Date().toISOString(),\n      draft,\n    };\n",
  "      createdAtUtc: new Date().toISOString(),\n      draft,\n      uiState: activeUiState.branchId === branchId\n        ? activeUiState\n        : emptyPosSaleUiState(branchId),\n    };\n",
  'Hold full UI state',
);

phaseFive = replaceOnce(
  phaseFive,
  "    writeStoredPosDraft(bill.draft);\n    window.location.reload();\n",
  "    writeStoredPosDraft(bill.draft);\n    writeStoredPosUiState(bill.uiState);\n    window.location.reload();\n",
  'Restore full UI state',
);

phaseFive = replaceOnce(
  phaseFive,
  "        !bill.draft ||\n        bill.draft.branchId !== branchId ||\n        !Array.isArray(bill.draft.lines)\n",
  "        !bill.draft ||\n        bill.draft.branchId !== branchId ||\n        !Array.isArray(bill.draft.lines) ||\n        !bill.uiState ||\n        bill.uiState.branchId !== branchId\n",
  'Validate held full UI state',
);

await writeFile(phaseFivePath, phaseFive);

console.log('Applied POS full-state restore upgrade.');
