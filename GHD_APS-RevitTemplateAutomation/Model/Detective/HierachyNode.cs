using GHD_RevitTemplateAutomation.RevitShared.Helpers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using static GHD_RevitTemplateAutomation.Helpers.Enums;

namespace GHD_RevitTemplateAutomation.RevitShared.Models.Detective
{
    public class HierarchyNode
    {
        private string name;
        public List<HierarchyNode> Children { get; set; }
        private double grade;
        public bool HasGrade { get; set; }
        public AECDiscipline Discipline { get; set; }

        public string Name
        {
            get => GetName();
            set { SetName(value); } 
        }

        public double Grade => GetGrade();

        public HierarchyNode(string n, AECDiscipline d = AECDiscipline.Undefined) 
        {
            SetName(n);
            Children = new List<HierarchyNode>();
            Discipline = d;
            HasGrade = true;
        }

        public void SetName(string n)
        {
            name = n;
        }

        private string GetName()
        {
            return name;
        }

        public void SetGrade(double g)
        { 
            grade = g;
        }

        private double GetGrade()
        {
            if (this.Children.Count == 0) return grade;

            grade = Children.Where(ch => ch.HasGrade)
                            .Select(x => x.Grade)
                            .Average();

            return grade;
        }

        public void AddNode(HierarchyNode node)
        { 
            Children.Add(node);
        }

        internal void Resolve()
        {
            if (Children.Any())
            {
                foreach (var ch in Children)
                {
                    ch.Resolve();
                }
            }
            else
            {
                DetectiveHelpers.ResolveByName(this);
            }

            GetGrade();
        }
    }
}
