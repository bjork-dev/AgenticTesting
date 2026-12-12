import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ZardStringTemplateOutletDirective } from './string-template-outlet.directive';

@Component({
  selector: 'test-stateful-child',
  template: '<span>Child</span>',
})
class StatefulChildComponent {
  static instances = 0;

  constructor() {
    StatefulChildComponent.instances++;
  }
}

@Component({
  imports: [StatefulChildComponent, ZardStringTemplateOutletDirective],
  template: `
    <ng-template #content let-value let-label="label">
      <span class="value">{{ value }} / {{ label }}</span>
      <test-stateful-child />
    </ng-template>
    <ng-container *zStringTemplateOutlet="content; context: context()"></ng-container>
  `,
})
class StringTemplateOutletHostComponent {
  readonly context = signal({ $implicit: 'before', label: 'initial' });
}

describe('ZardStringTemplateOutletDirective', () => {
  beforeEach(() => {
    StatefulChildComponent.instances = 0;
  });

  it('updates context values without recreating the embedded view', async () => {
    await TestBed.configureTestingModule({
      imports: [StringTemplateOutletHostComponent],
    }).compileComponents();

    const fixture = TestBed.createComponent(StringTemplateOutletHostComponent);
    fixture.detectChanges();
    await fixture.whenStable();

    expect(fixture.nativeElement.querySelector('.value')?.textContent?.trim()).toBe(
      'before / initial',
    );
    expect(StatefulChildComponent.instances).toBe(1);

    fixture.componentInstance.context.set({ $implicit: 'after', label: 'updated' });
    fixture.detectChanges();
    await fixture.whenStable();

    expect(fixture.nativeElement.querySelector('.value')?.textContent?.trim()).toBe(
      'after / updated',
    );
    expect(StatefulChildComponent.instances).toBe(1);
  });
});
