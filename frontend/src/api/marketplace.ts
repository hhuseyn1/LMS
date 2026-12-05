import { http } from '@/lib/http'
import type { MarketOrderStatus } from '@/types/enums'
import type { MarketBalance, MarketItem, MarketOrder, Page } from '@/types/models'

export interface MarketItemInput {
  name: string
  description: string | null
  imageUrl: string | null
  price: number
  /** Null means unlimited. */
  stock: number | null
  isActive: boolean
}

export const marketplaceApi = {
  items: () => http.get<MarketItem[]>('/Marketplace/Items'),
  createItem: (body: MarketItemInput) => http.post('/Marketplace/Items', { body }),
  updateItem: (id: string, body: MarketItemInput) => http.put(`/Marketplace/Items/${id}`, { body }),
  removeItem: (id: string) => http.delete(`/Marketplace/Items/${id}`),
  async uploadImage(file: File): Promise<string> {
    const form = new FormData()
    form.append('file', file, file.name)
    const path = await http.post<string>('/Marketplace/Items/Image:Upload', { form })
    return String(path).replace(/^"|"$/g, '')
  },

  balance: () => http.get<MarketBalance>('/Marketplace/Balance'),
  purchase: (itemId: string) => http.post<MarketOrder>(`/Marketplace/Items/${itemId}:Purchase`),
  myOrders: () => http.get<MarketOrder[]>('/Marketplace/Orders/My'),

  orders: (params: { skip?: number; take?: number; status?: MarketOrderStatus }) =>
    http.get<Page<MarketOrder>>('/Marketplace/Orders', { query: params }),
  setOrderStatus: (id: string, status: MarketOrderStatus) =>
    http.put(`/Marketplace/Orders/${id}/Status`, { body: { status } }),
}
