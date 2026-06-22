import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';

interface Product {
  id: number;
  name: string;
  description: string;
  price: number;
  stock: number;
  category: string;
}

const API = 'http://localhost:8090';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div style="font-family:Arial,sans-serif; max-width:1200px; margin:0 auto;">

      <nav style="background:#1565c0; padding:14px 24px; display:flex; justify-content:space-between; align-items:center; color:white; margin-bottom:24px;">
        <span style="font-size:22px; font-weight:bold;">🛒 ShopNow</span>
        <div>
          <button (click)="view='products'" style="background:transparent; border:1px solid white; color:white; padding:8px 16px; margin:0 4px; border-radius:4px; cursor:pointer;">Products</button>
          <button (click)="view='cart'" style="background:transparent; border:1px solid white; color:white; padding:8px 16px; margin:0 4px; border-radius:4px; cursor:pointer;">Cart ({{cartCount}})</button>
        </div>
      </nav>

      <!-- Products -->
      <div *ngIf="view === 'products'" style="padding:0 24px;">
        <h2>🛍️ Products</h2>
        <div *ngIf="loading" style="color:#888; padding:20px;">Loading...</div>
        <div *ngIf="error" style="color:#c62828; padding:12px; background:#ffebee; border-radius:4px; margin-bottom:16px;">{{error}}</div>
        <div style="display:grid; grid-template-columns:repeat(auto-fill,minmax(260px,1fr)); gap:20px; margin-top:16px;">
          <div *ngFor="let p of products" style="border:1px solid #e0e0e0; border-radius:8px; padding:16px; background:white;">
            <div style="font-size:11px; color:#888; text-transform:uppercase;">{{p.category}}</div>
            <h3 style="margin:6px 0;">{{p.name}}</h3>
            <p style="color:#555; font-size:14px; margin:0 0 12px 0;">{{p.description}}</p>
            <div style="display:flex; justify-content:space-between; align-items:center; gap:8px; flex-wrap:wrap;">
              <strong style="color:#2e7d32;">\${{p.price}}</strong>
              <span style="font-size:12px;" [style.color]="p.stock < 5 ? '#c62828' : '#555'">Stock: {{p.stock}}</span>
              <button (click)="addToCart(p)" [disabled]="p.stock===0"
                style="background:#2e7d32; color:white; border:none; padding:6px 12px; border-radius:4px; cursor:pointer;">
                Add 🛒
              </button>
            </div>
          </div>
        </div>
      </div>

      <!-- Cart -->
      <div *ngIf="view === 'cart'" style="padding:0 24px; max-width:700px;">
        <h2>🛒 Cart</h2>
        <div *ngIf="cart.length === 0" style="color:#888; font-style:italic;">Cart is empty.</div>
        <div *ngFor="let item of cart" style="display:flex; justify-content:space-between; align-items:center; padding:12px 0; border-bottom:1px solid #eee;">
          <span>{{item.name}} × {{item.quantity}}</span>
          <strong style="color:#2e7d32;">\${{(item.price * item.quantity).toFixed(2)}}</strong>
          <button (click)="removeFromCart(item)" style="background:#e53935; color:white; border:none; padding:4px 10px; border-radius:4px; cursor:pointer;">✕</button>
        </div>
        <div *ngIf="cart.length > 0" style="margin-top:20px; display:flex; justify-content:space-between; align-items:center;">
          <strong style="font-size:18px;">Total: \${{total.toFixed(2)}}</strong>
          <button (click)="placeOrder()" [disabled]="placing"
            style="background:#1565c0; color:white; border:none; padding:12px 24px; border-radius:4px; cursor:pointer; font-size:16px;">
            {{placing ? 'Placing...' : 'Place Order'}}
          </button>
        </div>
        <div *ngIf="orderMsg" style="margin-top:12px; padding:12px; border-radius:4px; background:#f5f5f5;"
          [style.color]="orderError ? '#c62828' : '#2e7d32'">{{orderMsg}}</div>
      </div>

    </div>
  `
})
export class AppComponent implements OnInit {
  view = 'products';
  products: Product[] = [];
  loading = true;
  error = '';
  cart: any[] = [];
  placing = false;
  orderMsg = '';
  orderError = false;

  get cartCount() { return this.cart.reduce((s: number, i: any) => s + i.quantity, 0); }
  get total() { return this.cart.reduce((s: number, i: any) => s + i.price * i.quantity, 0); }

  ngOnInit() {
    this.cart = JSON.parse(localStorage.getItem('cart') || '[]');
    fetch(`${API}/api/products/public`)
      .then(r => r.json())
      .then(data => { this.products = data; this.loading = false; })
      .catch(() => {
        this.loading = false;
        this.error = 'Cannot load products. API Gateway on port 8090 may not be ready yet.';
      });
  }

  addToCart(p: Product) {
    const existing = this.cart.find((i: any) => i.productId === p.id);
    if (existing) existing.quantity++;
    else this.cart.push({ productId: p.id, name: p.name, price: p.price, quantity: 1 });
    localStorage.setItem('cart', JSON.stringify(this.cart));
  }

  removeFromCart(item: any) {
    this.cart = this.cart.filter((i: any) => i.productId !== item.productId);
    localStorage.setItem('cart', JSON.stringify(this.cart));
  }

  placeOrder() {
    if (!this.cart.length) return;
    this.placing = true;
    fetch(`${API}/api/orders`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({
        userId: 'user1',
        items: this.cart.map((i: any) => ({ productId: i.productId, quantity: i.quantity }))
      })
    })
      .then(r => r.json())
      .then((order: any) => {
        this.orderMsg = '✅ Order placed! ID: ' + order.id;
        this.orderError = false;
        this.cart = [];
        localStorage.removeItem('cart');
        this.placing = false;
      })
      .catch(() => {
        this.orderMsg = '❌ Order failed. Check if order-service is running.';
        this.orderError = true;
        this.placing = false;
      });
  }
}
